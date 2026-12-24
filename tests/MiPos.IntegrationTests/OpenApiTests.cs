using System.Net.Http.Json;
using System.Text.Json;

namespace MiPos.IntegrationTests;

public class OpenApiTests(MiPosApiFactory factory) : IClassFixture<MiPosApiFactory>
{
    [Fact]
    public async Task EveryOperationHasAUniqueIdentifierFollowingTheConvention()
    {
        using var client = factory.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var operationIds = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var path in document.GetProperty("paths").EnumerateObject())
        {
            foreach (var property in path.Value.EnumerateObject())
            {
                if (property.Name is not ("get" or "put" or "post" or "delete" or "options" or "head" or "patch" or "trace"))
                {
                    continue;
                }

                var endpoint = $"{property.Name.ToUpperInvariant()} {path.Name}";
                Assert.True(property.Value.TryGetProperty("operationId", out var value),
                    $"{endpoint} is missing an operationId.");
                Assert.Equal(JsonValueKind.String, value.ValueKind);
                var operationId = value.GetString()!;
                Assert.Matches(@"\A[A-Z][A-Za-z0-9]*\z", operationId);

                Assert.True(operationIds.TryAdd(operationId, endpoint),
                    $"{endpoint} duplicates operationId '{operationId}' from {operationIds.GetValueOrDefault(operationId)}.");
            }
        }

        Assert.Equal("GET /api/v1/branches/{branchId}", operationIds["GetBranchById"]);
        Assert.Equal("GET /health", operationIds["GetHealth"]);
        Assert.Equal("POST /api/v1/telemetry/events", operationIds["WriteEvent"]);
    }

    [Theory]
    [InlineData("/api/v1/branches", "get", false)]
    [InlineData("/api/v1/branches/{branchId}", "get", null)]
    [InlineData("/api/v1/users", "get", false)]
    [InlineData("/api/v1/users", "post", true)]
    [InlineData("/api/v1/products", "get", false)]
    [InlineData("/api/v1/products", "post", false)]
    [InlineData("/api/v1/products/{productId}", "get", false)]
    [InlineData("/api/v1/products/{productId}", "put", false)]
    [InlineData("/api/v1/products/by-barcode", "get", false)]
    [InlineData("/api/v1/inventory", "get", true)]
    [InlineData("/api/v1/inventory/{productId}/movements", "get", true)]
    [InlineData("/api/v1/inventory/{productId}/movements", "post", true)]
    [InlineData("/api/v1/pos-settings", "get", true)]
    [InlineData("/api/v1/pos-settings", "put", true)]
    public async Task OperationScopeHeadersAreDocumented(string path, string method, bool? branchRequired)
    {
        using var client = factory.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var parameters = document.GetProperty("paths").GetProperty(path).GetProperty(method)
            .GetProperty("parameters").EnumerateArray()
            .Where(parameter => parameter.GetProperty("in").GetString() == "header")
            .ToDictionary(parameter => parameter.GetProperty("name").GetString()!);

        Assert.True(parameters["X-Business-Id"].GetProperty("required").GetBoolean());

        if (branchRequired is bool required)
        {
            var header = parameters["X-Branch-Id"];
            Assert.Equal(required, header.TryGetProperty("required", out var value) && value.GetBoolean());
        }
        else
        {
            Assert.DoesNotContain("X-Branch-Id", parameters.Keys);
        }
    }
}
