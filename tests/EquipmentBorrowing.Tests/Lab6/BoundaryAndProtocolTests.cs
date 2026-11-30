using System.Net;
using EquipmentBorrowing.Tests.Infrastructure;
using Xunit;

namespace EquipmentBorrowing.Tests.Lab6;

[Collection(ApiCollection.Name)]
public sealed class BoundaryAndProtocolTests : ApiTestBase
{
    public BoundaryAndProtocolTests(ApiHarness harness) : base(harness) { }

    [Fact, Trait("TC6", "E02")]
    public async Task E02_Loan_limit_allows_exact_limit_and_rejects_over_limit_atomically()
    {
        // Reset is provided per test; these independent subcases each reset explicitly.
        await Db.ResetAndSeedAsync();
        var ids = await FixtureIds.LoadAsync(Api);
        var single = await Api.PostAsync("/api/v1/borrowings",
            new EquipmentBorrowing.Contracts.CreateBorrowingRequest(ids.S3, ids.E2, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Created, single.Status);
        Assert.Equal(3, await Db.StudentActiveCountAsync("ST-300"));
        Assert.False(await Db.EquipmentAvailableAsync("EQ-002"));

        await Db.ResetAndSeedAsync();
        ids = await FixtureIds.LoadAsync(Api);
        var multiAtLimit = await Api.PostAsync("/api/v1/checkout-requests",
            new EquipmentBorrowing.Contracts.CheckoutRequest(ids.S1, new[] { ids.E2, ids.E6 }, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Created, multiAtLimit.Status);
        Assert.Equal(3, await Db.StudentActiveCountAsync("ST-100"));
        Assert.False(await Db.EquipmentAvailableAsync("EQ-002"));
        Assert.False(await Db.EquipmentAvailableAsync("EQ-006"));
        Assert.Equal(2, multiAtLimit.Json<EquipmentBorrowing.Contracts.CheckoutResponse>().Borrowings.Count);

        await Db.ResetAndSeedAsync();
        ids = await FixtureIds.LoadAsync(Api);
        var before = await Db.SnapshotAsync();
        var overLimit = await Api.PostAsync("/api/v1/checkout-requests",
            new EquipmentBorrowing.Contracts.CheckoutRequest(ids.S3, new[] { ids.E2, ids.E6 }, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Conflict, overLimit.Status);
        Assert.Equal("student_not_eligible_or_limit_reached", overLimit.ErrorCode);
        Assert.Equal(before, await Db.SnapshotAsync());
        Assert.Equal(2, await Db.StudentActiveCountAsync("ST-300"));
        Assert.True(await Db.EquipmentAvailableAsync("EQ-002"));
        Assert.True(await Db.EquipmentAvailableAsync("EQ-006"));
    }

    [Fact, Trait("TC6", "E03")]
    public async Task E03_Protocol_errors_have_expected_status_safe_body_and_no_writes()
    {
        var before = await Db.SnapshotAsync();
        var malformed = await Api.PostRawAsync("/api/v1/students", "{not-json");
        Assert.Equal(HttpStatusCode.BadRequest, malformed.Status);
        Assert.Equal("invalid_json", malformed.ErrorCode);

        var unknownField = await Api.PostRawAsync("/api/v1/students",
            "{\"studentNumber\":\"ST-500\",\"fullName\":\"New Student\",\"isEligible\":false}");
        Assert.Equal(HttpStatusCode.BadRequest, unknownField.Status);
        Assert.Equal("unknown_field", unknownField.ErrorCode);

        var invalidDate = await Api.PostRawAsync("/api/v1/borrowings",
            "{\"studentId\":4,\"equipmentId\":2,\"expectedReturnDate\":\"not-a-date\"}");
        Assert.Equal(HttpStatusCode.BadRequest, invalidDate.Status);
        Assert.Equal("invalid_json", invalidDate.ErrorCode);

        var missing = await Api.GetAsync("/api/v1/students/999999");
        Assert.Equal(HttpStatusCode.NotFound, missing.Status);
        Assert.NotNull(missing.ErrorCode);
        var unknownRoute = await Api.GetAsync("/api/v1/no-such-route");
        Assert.Equal(HttpStatusCode.NotFound, unknownRoute.Status);
        Assert.Equal("not_found", unknownRoute.ErrorCode);
        var wrongMethod = await Api.GetAsync("/api/v1/borrowings/1/return");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, wrongMethod.Status);
        Assert.Equal("method_not_allowed", wrongMethod.ErrorCode);

        var conflict = await Api.PostAsync("/api/v1/borrowings",
            new EquipmentBorrowing.Contracts.CreateBorrowingRequest(Ids.S2, Ids.E2, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Conflict, conflict.Status);
        Assert.Equal("student_not_eligible_or_limit_reached", conflict.ErrorCode);
        Assert.Equal(before, await Db.SnapshotAsync());
    }

    [Fact, Trait("TC6", "E06")]
    public async Task E06_Optional_fields_clear_and_protected_or_invalid_edits_leave_state_intact()
    {
        var clearContact = await Api.PutAsync($"/api/v1/students/{Ids.S1}",
            new EquipmentBorrowing.Contracts.StudentWriteRequest("ST-100", "Ada Cruz", null));
        Assert.Equal(HttpStatusCode.OK, clearContact.Status);
        Assert.Null(clearContact.Json<EquipmentBorrowing.Contracts.StudentDto>().Contact);
        Assert.Contains($"{Ids.S1}|ST-100|Ada Cruz|<null>|True|1", await Db.SnapshotAsync());

        var beforeRejected = await Db.SnapshotAsync();
        var blankRequired = await Api.PutAsync($"/api/v1/students/{Ids.S1}",
            new EquipmentBorrowing.Contracts.StudentWriteRequest("ST-100", "   ", null));
        Assert.Equal(HttpStatusCode.BadRequest, blankRequired.Status);
        Assert.Equal("invalid_student", blankRequired.ErrorCode);

        var duplicate = await Api.PutAsync($"/api/v1/students/{Ids.S1}",
            new EquipmentBorrowing.Contracts.StudentWriteRequest("ST-200", "Ada Cruz", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.Status);
        Assert.Equal("duplicate_student_number", duplicate.ErrorCode);

        var protectedAvailability = await Api.PostRawAsync($"/api/v1/equipment/{Ids.E1}", "{}");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, protectedAvailability.Status);
        var attemptedProtectedField = await Api.PutAsync($"/api/v1/equipment/{Ids.E1}",
            new { equipmentCode = "EQ-001", name = "Camera", description = "changed", isAvailable = true });
        Assert.Equal(HttpStatusCode.BadRequest, attemptedProtectedField.Status);
        Assert.Equal("unknown_field", attemptedProtectedField.ErrorCode);

        Assert.Equal(beforeRejected, await Db.SnapshotAsync());
        Assert.False(await Db.EquipmentAvailableAsync("EQ-001"));
        Assert.Single(await Db.BorrowingRowsAsync(), row => row.EquipmentCode == "EQ-001" && row.Status == "Active");
    }
}
