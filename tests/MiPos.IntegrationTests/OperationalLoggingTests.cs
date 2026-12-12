using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MiPos.IntegrationTests;

public class OperationalLoggingTests(MiPosApiFactory factory) : IClassFixture<MiPosApiFactory>
{
    [Fact]
    public async Task WritesRequestsExceptionsAndFlutterTelemetryToDailyFiles()
    {
        var directory = Directory.CreateTempSubdirectory("MiPosLogs-");
        try
        {
            string traceId;
            string successTraceId;
            await using (var app = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                    new Dictionary<string, string?> { ["OperationalLogs:Directory"] = directory.FullName }));
                builder.ConfigureServices(services =>
                    services.AddControllers().AddApplicationPart(typeof(ErrorProbeController).Assembly));
            }))
            {
                using var client = MiPosApiFactory.CreateAuthenticatedClient(app);
                using var requestWithDeviceTime = new HttpRequestMessage(HttpMethod.Get, "/api/v1/test-errors/unexpected");
                requestWithDeviceTime.Headers.Add("X-Device-DateTime", "2026-12-12T10:11:12.123456-05:00");
                using var failure = await client.SendAsync(requestWithDeviceTime);
                Assert.Equal(HttpStatusCode.InternalServerError, failure.StatusCode);
                traceId = Assert.Single(failure.Headers.GetValues("X-Trace-Id"));

                using var success = await client.PostAsJsonAsync("/api/v1/test-errors", new { name = "MiPos" });
                Assert.Equal(HttpStatusCode.OK, success.StatusCode);
                successTraceId = Assert.Single(success.Headers.GetValues("X-Trace-Id"));
                Assert.Equal("MiPos", (await success.Content.ReadFromJsonAsync<JsonElement>())
                    .GetProperty("data").GetProperty("name").GetString());

                var sends = Enumerable.Range(0, 8).Select(async _ =>
                {
                    using var result = await client.PostAsJsonAsync("/api/v1/telemetry/events", new
                    {
                        category = "AppEvent",
                        appEvent = "checkout.payment_submitted",
                        relatedTraceId = traceId,
                        deviceDateTime = DateTimeOffset.UtcNow
                    });
                    Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
                });
                await Task.WhenAll(sends);

                using var appError = await client.PostAsJsonAsync("/api/v1/telemetry/events", new
                {
                    category = "AppError",
                    appEvent = "checkout.payment_confirmation",
                    exception = "TimeoutException",
                    message = "Se agotó el tiempo de espera.",
                    deviceDateTime = "2026-12-12T10:11:12-05:00",
                    userId = Guid.NewGuid()
                });
                Assert.Equal(HttpStatusCode.NoContent, appError.StatusCode);

                using var apiException = await client.PostAsJsonAsync("/api/v1/telemetry/events", new
                {
                    category = "ApiException",
                    exception = "TimeoutException",
                    deviceDateTime = "2026-12-12T10:11:12-05:00"
                });
                Assert.Equal(HttpStatusCode.BadRequest, apiException.StatusCode);

                using var anonymous = app.CreateClient();
                anonymous.DefaultRequestHeaders.Add("X-Device-DateTime", "invalid");
                using var rejected = await anonymous.PostAsJsonAsync("/api/v1/telemetry/events", new { });
                Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
            }

            var userDirectory = Assert.Single(Directory.GetDirectories(Path.Combine(directory.FullName, "users")));
            var userRecords = ReadRecords(userDirectory);
            var request = Assert.Single(userRecords, record => Category(record) == "ApiRequest" &&
                record.GetProperty("traceId").GetString() == traceId);
            Assert.Equal(500, request.GetProperty("statusCodeResponse").GetInt32());
            Assert.Equal("2026-12-12T15:11:12.123456+00:00", request.GetProperty("deviceDateTime").GetString());
            Assert.All(userRecords.Where(record => Category(record) == "ApiRequest" &&
                record.GetProperty("traceId").GetString() != traceId),
                record => Assert.Equal(JsonValueKind.Null, record.GetProperty("deviceDateTime").ValueKind));
            Assert.Equal("ErrorProbe/Get", request.GetProperty("serviceName").GetString());
            Assert.Equal(traceId, request.GetProperty("response").GetProperty("error").GetProperty("traceId").GetString());
            var successLog = Assert.Single(userRecords, record => Category(record) == "ApiRequest" &&
                record.GetProperty("traceId").GetString() == successTraceId);
            Assert.Equal("MiPos", successLog.GetProperty("response").GetProperty("data").GetProperty("name").GetString());

            var failureLog = Assert.Single(userRecords, record => Category(record) == "ApiException");
            Assert.Equal(traceId, failureLog.GetProperty("traceId").GetString());
            Assert.DoesNotContain("Password=private", failureLog.GetRawText());

            var events = userRecords.Where(record => Category(record) == "AppEvent").ToArray();
            Assert.Equal(8, events.Length);
            Assert.All(events, record => Assert.Equal(traceId, record.GetProperty("relatedTraceId").GetString()));
            var appErrorLog = Assert.Single(userRecords, record => Category(record) == "AppError");
            Assert.Equal(Path.GetFileName(userDirectory), appErrorLog.GetProperty("userId").GetString());
            Assert.Equal("TimeoutException", appErrorLog.GetProperty("exception").GetString());
            Assert.Equal("2026-12-12T15:11:12+00:00", appErrorLog.GetProperty("deviceDateTime").GetString());

            var anonymousLog = Assert.Single(ReadRecords(Path.Combine(directory.FullName, "system")));
            Assert.Equal(401, anonymousLog.GetProperty("statusCodeResponse").GetInt32());
            Assert.Equal(JsonValueKind.Null, anonymousLog.GetProperty("deviceDateTime").ValueKind);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task DisabledOperationalLogsKeepApiAvailableWithoutWritingFiles()
    {
        var path = Path.Combine(Path.GetTempPath(), $"MiPosLogs-disabled-{Guid.NewGuid()}");
        await using (var app = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["OperationalLogs:Enabled"] = "false",
                    ["OperationalLogs:Directory"] = path
                }));
            builder.ConfigureServices(services =>
                services.AddControllers().AddApplicationPart(typeof(ErrorProbeController).Assembly));
        }))
        {
            using var client = MiPosApiFactory.CreateAuthenticatedClient(app);
            using var success = await client.PostAsJsonAsync("/api/v1/test-errors", new { name = "MiPos" });
            Assert.Equal(HttpStatusCode.OK, success.StatusCode);

            using var failure = await client.GetAsync("/api/v1/test-errors/unexpected");
            await ErrorHandlingTests.AssertApiError(failure, 500);

            using var telemetry = await client.PostAsJsonAsync("/api/v1/telemetry/events", new
            {
                category = "AppEvent",
                appEvent = "test.disabled_logging",
                deviceDateTime = DateTimeOffset.UtcNow
            });
            var error = await ErrorHandlingTests.AssertApiError(telemetry, 404);
            Assert.Equal("Telemetría deshabilitada", error.GetProperty("title").GetString());
        }

        Assert.False(Directory.Exists(path));
    }

    private static JsonElement[] ReadRecords(string directory) =>
        Directory.GetFiles(directory, "*.jsonl").SelectMany(File.ReadLines).Select(line =>
        {
            using var document = JsonDocument.Parse(line);
            return document.RootElement.Clone();
        }).ToArray();

    private static string? Category(JsonElement record) => record.GetProperty("category").GetString();
}
