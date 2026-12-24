using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using MiPos.Api.Errors;
using MiPos.Api.Identity;
using MiPos.Api.Logging;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.CashRegisters.Interfaces;
using MiPos.Application.CashRegisters.Services;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Services;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Identity.Services;
using MiPos.Application.Inventory.Interfaces;
using MiPos.Application.Inventory.Services;
using MiPos.Application.Orders.Interfaces;
using MiPos.Application.Orders.Services;
using MiPos.Application.Organization.Interfaces;
using MiPos.Application.Organization.Services;
using MiPos.Application.Payments.Interfaces;
using MiPos.Application.Payments.Services;
using MiPos.Application.RestaurantTables.Interfaces;
using MiPos.Application.RestaurantTables.Services;
using MiPos.Application.Typologies.Interfaces;
using MiPos.Application.Typologies.Services;
using MiPos.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

const string corsPolicy = "PosWeb";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(corsPolicy, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressMapClientErrors = true;
        options.InvalidModelStateResponseFactory = context =>
        {
            var error = ApiError.FromRequest(context.HttpContext, "Solicitud inválida",
                "Revisa los datos enviados e inténtalo de nuevo.");
            return new JsonResult(new ApiResponse<object> { Error = error })
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
        };
    });
builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("AppTelemetry", context =>
    {
        var userId = OperationalLog.GetUserId(context);
        return RateLimitPartition.GetFixedWindowLimiter(userId, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1)
        });
    });
});
builder.Services.AddSingleton<OperationalLogWriter>();
builder.Services.AddHostedService(services => services.GetRequiredService<OperationalLogWriter>());
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[JwtBearerDefaults.AuthenticationScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };
        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, _) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, context.Document)] = []
            });
        }

        var headers = metadata.OfType<OperationHeadersAttribute>().LastOrDefault();
        if (headers is not null)
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(CreateScopeHeader(OperationContext.BusinessHeader, required: true));
            if (headers.Branch != BranchHeader.Omitted)
            {
                operation.Parameters.Add(CreateScopeHeader(OperationContext.BranchHeader,
                    required: headers.Branch == BranchHeader.Required));
            }

            if (headers.RequiresDeviceDateTime)
            {
                operation.Parameters.Add(CreateScopeHeader(OperationContext.DeviceDateTimeHeader,
                    required: true, format: "date-time"));
            }
        }

        return Task.CompletedTask;
    });
});
builder.Services.AddMiPosAuthentication(builder.Configuration);
builder.Services.AddScoped<OperationContext>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<ITypologyService, TypologyService>();
builder.Services.AddScoped<IBusinessService, BusinessService>();
builder.Services.AddScoped<IBranchService, BranchService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IPaymentsService, PaymentsService>();
builder.Services.AddScoped<ICashRegisterSessionService, CashRegisterSessionService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IRestaurantTableService, RestaurantTableService>();
builder.Services.AddDbContext<IMiPosDbContext, MiPosDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required to use PostgreSQL.");
    }

    options.UseNpgsql(connectionString);
});

var app = builder.Build();

app.UseRouting();
if (app.Services.GetRequiredService<OperationalLogWriter>().Enabled)
{
    app.UseMiddleware<ApiRequestLoggingMiddleware>();
}
app.UseExceptionHandler();
app.UseStatusCodePages(async context =>
{
    var httpContext = context.HttpContext;
    var status = httpContext.Response.StatusCode;
    if (!httpContext.Request.Path.StartsWithSegments("/api") ||
        httpContext.RequestAborted.IsCancellationRequested ||
        status == StatusCodes.Status499ClientClosedRequest)
    {
        return;
    }

    var (title, message) = status switch
    {
        StatusCodes.Status400BadRequest => ("Solicitud inválida", "Revisa los datos enviados e inténtalo de nuevo."),
        StatusCodes.Status401Unauthorized => ("Autenticación requerida", "Inicia sesión para continuar."),
        StatusCodes.Status403Forbidden => ("Acceso denegado", "No tienes permiso para realizar esta operación."),
        StatusCodes.Status404NotFound => ("Recurso no encontrado", "No se encontró el recurso solicitado."),
        StatusCodes.Status405MethodNotAllowed => ("Método no permitido", "El recurso no admite el método solicitado."),
        StatusCodes.Status415UnsupportedMediaType => ("Formato no admitido", "El formato del contenido enviado no es compatible."),
        StatusCodes.Status429TooManyRequests => ("Demasiadas solicitudes", "Intenta de nuevo más tarde."),
        >= 500 => ("Error del servidor", "Ocurrió un error al procesar la solicitud."),
        _ => ("No se pudo procesar la solicitud", "Revisa la solicitud e inténtalo de nuevo.")
    };

    var error = ApiError.FromRequest(httpContext, title, message);
    await httpContext.Response.WriteAsJsonAsync(new ApiResponse<object> { Error = error }, httpContext.RequestAborted);
});

app.UseCors(corsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.DisableDefaultFonts()
        .AddPreferredSecuritySchemes(JwtBearerDefaults.AuthenticationScheme));
}

app.MapControllers();

app.Run();

static OpenApiParameter CreateScopeHeader(string name, bool required, string format = "uuid") => new()
{
    Name = name,
    In = ParameterLocation.Header,
    Required = required,
    Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = format }
};

public partial class Program;
