using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiPos.Api.Identity;
using MiPos.Application.Catalog.Services;
using MiPos.Application.Identity.Models;
using MiPos.Application.Identity.Services;
using MiPos.Application.Organization.Services;
using MiPos.Domain.Constants.Identity;
using MiPos.Domain.Entities.Identity;
using MiPos.Infrastructure.Persistence;

namespace MiPos.IntegrationTests;

public class MiPosApiFactory : WebApplicationFactory<Program>
{
    protected string LogDirectory { get; } = Path.Combine(Path.GetTempPath(), "MiPosTests", Guid.NewGuid().ToString());

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = key,
            ["OperationalLogs:Directory"] = LogDirectory
        }));
    }

    internal static BusinessService CreateBusinessService(MiPosDbContext dbContext)
    {
        var requestContext = new RequestContext(new HttpContextAccessor());
        return new BusinessService(dbContext, new PasswordHasher<User>(), new BranchService(dbContext),
            new RoleService(dbContext, requestContext), new CategoryService(dbContext));
    }

    internal static void SetScopeHeader(HttpClient client, string header, Guid? value)
    {
        client.DefaultRequestHeaders.Remove(header);
        if (value.HasValue)
        {
            client.DefaultRequestHeaders.Add(header, value.Value.ToString());
        }
    }

    internal static HttpClient CreateAuthenticatedClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        Authorize(factory, client, Guid.NewGuid());
        return client;
    }

    internal static void Authorize(WebApplicationFactory<Program> factory, HttpClient client, Guid businessId, params string[] permissions)
    {
        var generator = factory.Services.GetRequiredService<JwtTokenGenerator>();
        var token = generator.Generate(new AuthenticatedUser
        {
            UserId = Guid.NewGuid(), BusinessId = businessId, RoleCode = RoleCodes.Cashier,
            Permissions = [.. permissions]
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
