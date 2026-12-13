using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace MiPos.IntegrationTests;

public class CorsTests(MiPosApiFactory factory) : IClassFixture<MiPosApiFactory>
{
    [Fact]
    public async Task PreflightAllowsPosOrigin()
    {
        using var api = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        "Host=localhost;Database=mipos_cors_test;Username=postgres;Password=postgres",
                    ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
                })));

        using var client = api.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/login");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        using var response = await client.SendAsync(request);

        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
        Assert.Contains("http://localhost:5173", origins);
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NoContent);
    }
}
