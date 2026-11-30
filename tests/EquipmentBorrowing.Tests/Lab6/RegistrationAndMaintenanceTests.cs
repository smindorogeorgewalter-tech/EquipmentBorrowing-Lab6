using System.Net;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Tests.Infrastructure;
using Xunit;

namespace EquipmentBorrowing.Tests.Lab6;

/// <summary>UC-12 through UC-16: registration, updates, eligibility and preserved history.</summary>
[Collection(ApiCollection.Name)]
public sealed class RegistrationAndMaintenanceTests : ApiTestBase
{
    public RegistrationAndMaintenanceTests(ApiHarness harness) : base(harness) { }

    [Fact, Trait("TC6", "U12")]
    public async Task U12_Register_student_returns_location_and_persists_defaults()
    {
        var before = await Db.SnapshotAsync();
        var response = await Api.PostAsync("/api/v1/students",
            new StudentWriteRequest("ST-500", "Eli Tan", "  eli@example.test  "));

        Assert.Equal(HttpStatusCode.Created, response.Status);
        Assert.NotNull(response.Location);
        var created = response.Json<StudentDto>();
        Assert.True(created.Id > 0);
        Assert.Equal("ST-500", created.StudentNumber);
        Assert.Equal("Eli Tan", created.FullName);
        Assert.Equal("eli@example.test", created.Contact);
        Assert.True(created.IsEligible);

        var fetched = await Api.GetAsync(response.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, fetched.Status);
        Assert.Equal(created, fetched.Json<StudentDto>());

        var after = await Db.SnapshotAsync();
        Assert.Contains($"{created.Id}|ST-500|Eli Tan|eli@example.test|True|0", after);
        Assert.Equal(before, string.Join("\n", after.Split('\n').Where(line => !line.Contains("|ST-500|"))));
    }

    [Fact, Trait("TC6", "U13")]
    public async Task U13_Search_and_update_student_preserves_identity_and_borrowing_history()
    {
        var matched = await Api.GetAsync("/api/v1/students?search=ST-100");
        Assert.Equal(HttpStatusCode.OK, matched.Status);
        var student = Assert.Single(matched.Json<StudentDto[]>());
        Assert.Equal(Ids.S1, student.Id);
        var none = await Api.GetAsync("/api/v1/students?search=NO-SUCH-STUDENT");
        Assert.Equal(HttpStatusCode.OK, none.Status);
        Assert.Empty(none.Json<StudentDto[]>());

        var historyBefore = (await Api.GetAsync($"/api/v1/students/{Ids.S1}/borrowings")).Json<BorrowingDto[]>();
        var rowsBefore = await Db.BorrowingRowsAsync();
        var update = await Api.PutAsync($"/api/v1/students/{Ids.S1}",
            new StudentWriteRequest("ST-100", "Ada Cruz Updated", "new contact"));
        Assert.Equal(HttpStatusCode.OK, update.Status);
        var updated = update.Json<StudentDto>();
        Assert.Equal(Ids.S1, updated.Id);
        Assert.Equal("Ada Cruz Updated", updated.FullName);
        Assert.Equal("new contact", updated.Contact);

        var historyAfter = (await Api.GetAsync($"/api/v1/students/{Ids.S1}/borrowings")).Json<BorrowingDto[]>();
        Assert.Equal(historyBefore.Select(b => b.Id).Order(), historyAfter.Select(b => b.Id).Order());
        Assert.Equal(historyBefore.Select(b => (b.Id, b.EquipmentId, b.Status, b.ReturnedDate)).OrderBy(x => x.Id),
            historyAfter.Select(b => (b.Id, b.EquipmentId, b.Status, b.ReturnedDate)).OrderBy(x => x.Id));
        Assert.Equal(rowsBefore, await Db.BorrowingRowsAsync());
        Assert.Contains($"{Ids.S1}|ST-100|Ada Cruz Updated|new contact|True|1", await Db.SnapshotAsync());
    }

    [Fact, Trait("TC6", "U14")]
    public async Task U14_Eligibility_blocks_issue_but_allows_return_then_reenabled_issue()
    {
        var restricted = await Api.PatchAsync($"/api/v1/students/{Ids.S1}/eligibility", new StudentEligibilityRequest(false));
        Assert.Equal(HttpStatusCode.OK, restricted.Status);
        Assert.False(restricted.Json<StudentDto>().IsEligible);

        var baseline = await Db.SnapshotAsync();
        var rejected = await Api.PostAsync("/api/v1/borrowings",
            new CreateBorrowingRequest(Ids.S1, Ids.E2, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Conflict, rejected.Status);
        Assert.Equal("student_not_eligible_or_limit_reached", rejected.ErrorCode);
        Assert.Equal(baseline, await Db.SnapshotAsync());

        var initialHistory = (await Api.GetAsync($"/api/v1/students/{Ids.S1}/borrowings")).Json<BorrowingDto[]>();
        var originalLoan = Assert.Single(initialHistory, row => row.EquipmentId == Ids.E1);
        var returned = await Api.PostRawAsync($"/api/v1/borrowings/{originalLoan.Id}/return", "{}");
        Assert.Equal(HttpStatusCode.OK, returned.Status);
        Assert.Equal("Returned", returned.Json<BorrowingDto>().Status);
        Assert.Equal(D, returned.Json<BorrowingDto>().ReturnedDate);

        var allowed = await Api.PatchAsync($"/api/v1/students/{Ids.S1}/eligibility", new StudentEligibilityRequest(true));
        Assert.Equal(HttpStatusCode.OK, allowed.Status);
        Assert.True(allowed.Json<StudentDto>().IsEligible);
        var created = await Api.PostAsync("/api/v1/borrowings",
            new CreateBorrowingRequest(Ids.S1, Ids.E2, D.AddDays(2)));
        Assert.Equal(HttpStatusCode.Created, created.Status);
        var dto = created.Json<BorrowingDto>();
        Assert.Equal(Ids.S1, dto.StudentId);
        Assert.Equal(Ids.E2, dto.EquipmentId);
        Assert.Equal(1, await Db.StudentActiveCountAsync("ST-100"));
        Assert.False(await Db.EquipmentAvailableAsync("EQ-002"));
        Assert.Contains(await Db.BorrowingRowsAsync(), row => row.Id == dto.Id && row.Status == "Active");
        Assert.Contains(await Db.BorrowingRowsAsync(), row => row.Id == originalLoan.Id && row.Status == "Returned" && row.ReturnedDate == D);
    }

    [Fact, Trait("TC6", "U15")]
    public async Task U15_Register_equipment_is_available_and_normalized_duplicate_is_rejected()
    {
        var countBefore = await Db.CountAsync("Equipment");
        var response = await Api.PostAsync("/api/v1/equipment",
            new EquipmentWriteRequest("EQ-008", "Webcam", null));
        Assert.Equal(HttpStatusCode.Created, response.Status);
        Assert.NotNull(response.Location);
        var created = response.Json<EquipmentDto>();
        Assert.True(created.Id > 0);
        Assert.Equal("EQ-008", created.EquipmentCode);
        Assert.True(created.IsAvailable);
        Assert.Equal(created, (await Api.GetAsync(response.Location!.ToString())).Json<EquipmentDto>());

        var duplicate = await Api.PostAsync("/api/v1/equipment",
            new EquipmentWriteRequest(" eq-001 ", "Duplicate camera", null));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.Status);
        Assert.Equal("duplicate_equipment_code", duplicate.ErrorCode);
        Assert.Equal(countBefore + 1, await Db.CountAsync("Equipment"));
        Assert.True(await Db.EquipmentAvailableAsync("EQ-008"));
        Assert.Contains($"{created.Id}|EQ-008|Webcam|<null>|True", await Db.SnapshotAsync());
    }

    [Fact, Trait("TC6", "U16")]
    public async Task U16_Update_equipment_preserves_availability_and_history()
    {
        var historyBefore = (await Api.GetAsync($"/api/v1/equipment/{Ids.E1}/borrowings")).Json<BorrowingDto[]>();
        var beforeRows = await Db.BorrowingRowsAsync();
        var response = await Api.PutAsync($"/api/v1/equipment/{Ids.E1}",
            new EquipmentWriteRequest("EQ-001", "Camera Updated", "refreshed description"));
        Assert.Equal(HttpStatusCode.OK, response.Status);
        var updated = response.Json<EquipmentDto>();
        Assert.Equal(Ids.E1, updated.Id);
        Assert.Equal("Camera Updated", updated.Name);
        Assert.Equal("refreshed description", updated.Description);
        Assert.False(updated.IsAvailable);

        var historyAfter = (await Api.GetAsync($"/api/v1/equipment/{Ids.E1}/borrowings")).Json<BorrowingDto[]>();
        Assert.Equal(historyBefore.Select(b => (b.Id, b.StudentId, b.EquipmentId, b.Status)),
            historyAfter.Select(b => (b.Id, b.StudentId, b.EquipmentId, b.Status)));
        Assert.Equal(beforeRows, await Db.BorrowingRowsAsync());
        Assert.False(await Db.EquipmentAvailableAsync("EQ-001"));
        Assert.Contains($"{Ids.E1}|EQ-001|Camera Updated|refreshed description|False", await Db.SnapshotAsync());
    }
}
