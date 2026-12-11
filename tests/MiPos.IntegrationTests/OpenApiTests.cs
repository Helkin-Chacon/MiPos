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
}
