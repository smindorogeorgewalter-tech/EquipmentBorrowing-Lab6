using System.Net;
using EquipmentBorrowing.Api;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Infrastructure.Persistence;
using EquipmentBorrowing.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace EquipmentBorrowing.Tests.Lab6;

[Collection(ApiCollection.Name)]
public sealed class ConstraintAndRollbackTests : ApiTestBase
{
    public ConstraintAndRollbackTests(ApiHarness harness) : base(harness) { }

    [Fact, Trait("TC6", "E01")]
    public async Task E01_Normalized_identifiers_conflict_over_http_and_postgres_rejects_duplicates()
    {
        var studentCount = await Db.CountAsync("Students");
        var equipmentCount = await Db.CountAsync("Equipment");
        var studentDuplicate = await Api.PostAsync("/api/v1/students",
            new StudentWriteRequest(" st-100 ", "Duplicate", null));
        Assert.Equal(HttpStatusCode.Conflict, studentDuplicate.Status);
        Assert.Equal("duplicate_student_number", studentDuplicate.ErrorCode);
        var equipmentDuplicate = await Api.PostAsync("/api/v1/equipment",
            new EquipmentWriteRequest(" eq-001 ", "Duplicate", null));
        Assert.Equal(HttpStatusCode.Conflict, equipmentDuplicate.Status);
        Assert.Equal("duplicate_equipment_code", equipmentDuplicate.ErrorCode);

        await AssertUniqueViolationAsync("""
            INSERT INTO "Students" ("StudentNumber","Name","ContactInformation","IsAllowedToBorrow","ActiveBorrowings")
            VALUES ('ST-100','Duplicate',NULL,TRUE,0)
            """);
        await AssertUniqueViolationAsync("""
            INSERT INTO "Equipment" ("EquipmentIdentifier","Name","Description","IsAvailable")
            VALUES ('EQ-001','Duplicate',NULL,TRUE)
            """);

        Assert.Equal(studentCount, await Db.CountAsync("Students"));
        Assert.Equal(equipmentCount, await Db.CountAsync("Equipment"));
    }

    [Fact, Trait("TC6", "E05")]
    public async Task E05_Stale_and_direct_conflicting_active_borrow_are_rejected_without_partial_items()
    {
        var first = await Api.PostAsync("/api/v1/borrowings", new CreateBorrowingRequest(Ids.S4, Ids.E2, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Created, first.Status);
        var firstDto = first.Json<BorrowingDto>();

        var stale = await Api.PostAsync("/api/v1/borrowings", new CreateBorrowingRequest(Ids.S1, Ids.E2, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Conflict, stale.Status);
        Assert.Equal("equipment_unavailable", stale.ErrorCode);

        var beforeMulti = await Db.SnapshotAsync();
        var multi = await Api.PostAsync("/api/v1/checkout-requests",
            new CheckoutRequest(Ids.S1, new[] { Ids.E6, Ids.E2 }, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Conflict, multi.Status);
        Assert.Equal(beforeMulti, await Db.SnapshotAsync());
        Assert.True(await Db.EquipmentAvailableAsync("EQ-006"));
        Assert.Equal(1, (await Db.BorrowingRowsAsync()).Count(row => row.EquipmentCode == "EQ-002" && row.Status == "Active"));

        await AssertUniqueViolationAsync($"""
            INSERT INTO "Borrowings" ("StudentId","EquipmentId","BorrowDate","ExpectedReturnDate","ReturnedDate","Status")
            SELECT "StudentId","EquipmentId","BorrowDate",DATE '{D.AddDays(3):yyyy-MM-dd}',NULL,'Active'
            FROM "Borrowings" WHERE "Id" = {firstDto.Id}
            """);
        Assert.Equal(firstDto.Id, Assert.Single(await Db.BorrowingRowsAsync(), row => row.EquipmentCode == "EQ-002" && row.Status == "Active").Id);
        Assert.Equal(1, await Db.StudentActiveCountAsync("ST-400"));
    }

    [Fact, Trait("TC6", "E04")]
    public async Task E04_Failure_after_successful_save_is_safe_500_and_transaction_rolls_back()
    {
        var before = await Db.SnapshotAsync();
        var fault = new ThrowAfterSuccessfulSaveInterceptor();
        using var factory = new ApiFactory(services =>
        {
            services.AddSingleton(fault);
            services.ConfigureDbContext<EquipmentBorrowingDbContext>((provider, options) =>
                options.AddInterceptors(provider.GetRequiredService<ThrowAfterSuccessfulSaveInterceptor>()));
        });
        var api = new TestApi(factory.CreateClient());
        var response = await api.PostAsync("/api/v1/checkout-requests",
            new CheckoutRequest(Ids.S4, new[] { Ids.E2, Ids.E6 }, D.AddDays(2)));

        Assert.True(fault.WasTriggered, "Fault must occur after EF reports a successful PostgreSQL SaveChanges within the request transaction.");
        Assert.Equal(HttpStatusCode.InternalServerError, response.Status);
        Assert.Equal("server_error", response.ErrorCode);
        Assert.Equal(before, await Db.SnapshotAsync());
        Assert.True(await Db.EquipmentAvailableAsync("EQ-002"));
        Assert.True(await Db.EquipmentAvailableAsync("EQ-006"));
    }

    private async Task AssertUniqueViolationAsync(string sql)
    {
        await using var connection = await Db.OpenFreshAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }
}

/// <summary>Throws only after EF successfully saves, while the HTTP endpoint's transaction is open.</summary>
public sealed class ThrowAfterSuccessfulSaveInterceptor : SaveChangesInterceptor
{
    private int _wasTriggered;
    public bool WasTriggered => Volatile.Read(ref _wasTriggered) == 1;

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Interlocked.Exchange(ref _wasTriggered, 1);
        throw new InvalidOperationException("Injected failure after a successful database write.");
    }
}
