using System.Net;
using System.Net.Http.Json;
using System.Text;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Desktop.Services;
using EquipmentBorrowing.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Xunit;

namespace EquipmentBorrowing.Tests.Lab6;

[Collection(ApiCollection.Name)]
public sealed class TransportOutcomeTests : ApiTestBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public TransportOutcomeTests(ApiHarness harness) : base(harness) { }

    [Fact, Trait("TC6", "E07")]
    public async Task E07a_Unreachable_transport_has_no_response_and_is_not_retried()
    {
        var handler = new CountingFailureHandler();
        var client = new EquipmentBorrowingApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") });
        var error = await Assert.ThrowsAsync<ApiClientException>(() => client.BorrowAsync(
            new CreateBorrowingRequest(Ids.S4, Ids.E2, D.AddDays(2))));

        Assert.Equal(1, handler.Calls);
        Assert.Null(error.StatusCode);
        Assert.True(error.IsConnectionFailure);
        Assert.True(error.OutcomeMayBeUnknown);
        Assert.Contains("No HTTP response", error.Message);
    }

    [Fact, Trait("TC6", "E07")]
    public async Task E07b_Reachable_safe_500_is_reported_as_server_error()
    {
        var before = await Db.SnapshotAsync();
        var fault = new ThrowAfterSuccessfulSaveInterceptor();
        using var factory = new ApiFactory(services =>
        {
            services.AddSingleton(fault);
            services.ConfigureDbContext<EquipmentBorrowing.Infrastructure.Persistence.EquipmentBorrowingDbContext>((provider, options) =>
                options.AddInterceptors(provider.GetRequiredService<ThrowAfterSuccessfulSaveInterceptor>()));
        });
        var client = new EquipmentBorrowingApiClient(factory.CreateClient());
        var error = await Assert.ThrowsAsync<ApiClientException>(() => client.BorrowAsync(
            new CreateBorrowingRequest(Ids.S4, Ids.E2, D.AddDays(2))));

        Assert.True(fault.WasTriggered);
        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
        Assert.False(error.IsConnectionFailure);
        Assert.False(error.OutcomeMayBeUnknown);
        Assert.Contains("server error", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, await Db.SnapshotAsync());
    }

    [Fact, Trait("TC6", "E07")]
    public async Task E07c_Lost_commit_acknowledgement_is_unknown_without_retry_then_fresh_state_is_checked()
    {
        var handler = new CommitThenDropResponseHandler(Harness.Factory.CreateClient());
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        var client = new EquipmentBorrowingApiClient(http);
        var error = await Assert.ThrowsAsync<ApiClientException>(() => client.BorrowAsync(
            new CreateBorrowingRequest(Ids.S4, Ids.E2, D.AddDays(2))));

        Assert.Equal(1, handler.Calls); // no automatic retry after an unknown mutation outcome
        Assert.Null(error.StatusCode);
        Assert.True(error.IsConnectionFailure);
        Assert.True(error.OutcomeMayBeUnknown);
        Assert.Contains("refresh before retrying", error.Message, StringComparison.OrdinalIgnoreCase);

        // This fresh PostgreSQL read is the caller's first safe step before any further action.
        var row = Assert.Single(await Db.BorrowingRowsAsync(), item => item.EquipmentCode == "EQ-002");
        Assert.Equal("ST-400", row.StudentNumber);
        Assert.Equal("Active", row.Status);
        Assert.False(await Db.EquipmentAvailableAsync("EQ-002"));
        Assert.Equal(1, await Db.StudentActiveCountAsync("ST-400"));
    }

    [Fact, Trait("TC6", "E08")]
    public async Task E08_Created_state_survives_disposed_http_context_and_is_read_from_fresh_connection()
    {
        int borrowingId;
        string location;
        using (var firstClient = Harness.Factory.CreateClient())
        using (var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/borrowings")
        {
            Content = System.Net.Http.Json.JsonContent.Create(
                new CreateBorrowingRequest(Ids.S4, Ids.E2, D.AddDays(2)), options: JsonOptions)
        })
        using (var response = await firstClient.SendAsync(request))
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            location = response.Headers.Location!.ToString();
            var dto = (await response.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions))!;
            borrowingId = dto.Id;
        }

        // The HTTP client's scoped DbContext has been disposed; Db opens a new physical PostgreSQL connection.
        var row = Assert.Single(await Db.BorrowingRowsAsync(), item => item.Id == borrowingId);
        Assert.Equal("ST-400", row.StudentNumber);
        Assert.Equal("EQ-002", row.EquipmentCode);
        Assert.Equal("Active", row.Status);
        Assert.False(await Db.EquipmentAvailableAsync("EQ-002"));

        using var secondClient = Harness.Factory.CreateClient();
        using var fetched = await secondClient.GetAsync(location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        var persisted = (await fetched.Content.ReadFromJsonAsync<BorrowingDto>(JsonOptions))!;
        Assert.Equal(borrowingId, persisted.Id);
        Assert.Equal("Active", persisted.Status);
    }

    private sealed class CountingFailureHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            throw new HttpRequestException("Simulated unreachable API.");
        }
    }

    private sealed class CommitThenDropResponseHandler(HttpClient api) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            using var replay = new HttpRequestMessage(request.Method, request.RequestUri);
            foreach (var header in request.Headers)
                replay.Headers.TryAddWithoutValidation(header.Key, header.Value);
            if (request.Content is not null)
            {
                var content = new ByteArrayContent(await request.Content.ReadAsByteArrayAsync(cancellationToken));
                foreach (var header in request.Content.Headers)
                    content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                replay.Content = content;
            }
            using var response = await api.SendAsync(replay, cancellationToken);
            throw new HttpRequestException("Simulated lost commit acknowledgement after API commit.");
        }
    }
}
