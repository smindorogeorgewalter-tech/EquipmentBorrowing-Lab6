using System.Net;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Tests.Infrastructure;
using Xunit;

namespace EquipmentBorrowing.Tests.Lab6;

/// <summary>Read-only scenarios: TC6-U01, U02, U04, U07, U08, U09. Each asserts the database is unchanged.</summary>
[Collection(ApiCollection.Name)]
public sealed class ReadUseCaseTests : ApiTestBase
{
    public ReadUseCaseTests(ApiHarness harness) : base(harness) { }

    private async Task<BorrowingDto[]> BorrowingsAsync(string query = "")
    {
        var response = await Api.GetAsync("/api/v1/borrowings" + query);
        Assert.Equal(HttpStatusCode.OK, response.Status);
        return response.Json<BorrowingDto[]>();
    }

    // ---------- TC6-U01 Catalog (UC-01; API-01) ----------
    [Fact, Trait("TC6", "U01")]
    public async Task U01_Catalog_returns_exactly_seven_items_then_empty_array()
    {
        var before = await Db.SnapshotAsync();

        var response = await Api.GetAsync("/api/v1/equipment");
        Assert.Equal(HttpStatusCode.OK, response.Status);
        var items = response.Json<EquipmentDto[]>();

        Assert.Equal(7, items.Length);
        Assert.Equal(
            new[] { "EQ-001", "EQ-002", "EQ-003", "EQ-004", "EQ-005", "EQ-006", "EQ-007" },
            items.Select(i => i.EquipmentCode).ToArray());
        Assert.Equal(
            new[] { "Camera", "Laptop", "Projector", "Tablet", "Microphone", "Tripod", "Speaker" },
            items.Select(i => i.Name).ToArray());
        Assert.Equal(
            new[] { false, true, true, false, false, true, true },
            items.Select(i => i.IsAvailable).ToArray());
        Assert.Equal(7, items.Select(i => i.Id).Distinct().Count());
        Assert.All(items, i => Assert.True(i.Id > 0));
        Assert.Equal(Ids.E1, items[0].Id);
        Assert.Equal(before, await Db.SnapshotAsync());

        // Empty data: no equipment at all.
        await Db.ClearAllAsync();
        var empty = await Api.GetAsync("/api/v1/equipment");
        Assert.Equal(HttpStatusCode.OK, empty.Status);
        Assert.Equal("[]", empty.Body.Trim());
        Assert.Empty(empty.Json<EquipmentDto[]>());
    }

    // ---------- TC6-U02 Available filtering (UC-02; API-01) ----------
    [Fact, Trait("TC6", "U02")]
    public async Task U02_Available_filter_includes_only_E2_E3_E6_E7_then_empty()
    {
        var before = await Db.SnapshotAsync();

        var response = await Api.GetAsync("/api/v1/equipment?available=true");
        Assert.Equal(HttpStatusCode.OK, response.Status);
        var codes = response.Json<EquipmentDto[]>().Select(i => i.EquipmentCode).ToArray();

        Assert.Equal(new[] { "EQ-002", "EQ-003", "EQ-006", "EQ-007" }, codes);
        Assert.DoesNotContain("EQ-001", codes); // E1 borrowed
        Assert.DoesNotContain("EQ-004", codes); // E4 borrowed
        Assert.DoesNotContain("EQ-005", codes); // E5 borrowed
        Assert.Equal(before, await Db.SnapshotAsync());

        // Nothing available.
        await Db.ExecuteAsync("""UPDATE "Equipment" SET "IsAvailable" = FALSE""");
        var none = await Api.GetAsync("/api/v1/equipment?available=true");
        Assert.Equal(HttpStatusCode.OK, none.Status);
        Assert.Equal("[]", none.Body.Trim());
    }

    // ---------- TC6-U04 Active borrowings (UC-04; API-14) ----------
    [Fact, Trait("TC6", "U04")]
    public async Task U04_Active_borrowings_are_E1_E4_E5_with_correct_students_and_exclude_returned_E3()
    {
        var before = await Db.SnapshotAsync();

        var rows = await BorrowingsAsync("?status=Active");

        Assert.Equal(3, rows.Length);
        Assert.Equal(
            new[] { "EQ-001/ST-100", "EQ-004/ST-300", "EQ-005/ST-300" },
            rows.Select(r => $"{r.EquipmentCode}/{r.StudentNumber}").ToArray());
        Assert.Equal(
            new[] { "Camera/Ada Cruz", "Tablet/Cara Lim", "Microphone/Cara Lim" },
            rows.Select(r => $"{r.EquipmentName}/{r.StudentName}").ToArray());
        Assert.All(rows, r =>
        {
            Assert.Equal("Active", r.Status);
            Assert.Null(r.ReturnedDate);
        });
        Assert.Equal(Ids.E1, rows[0].EquipmentId);
        Assert.Equal(Ids.S1, rows[0].StudentId);
        Assert.DoesNotContain(rows, r => r.EquipmentCode == "EQ-003");
        Assert.Equal(before, await Db.SnapshotAsync());
    }

    // ---------- TC6-U07 Student history (UC-07; API-03, API-15) ----------
    [Fact, Trait("TC6", "U07")]
    public async Task U07_Student_history_has_correct_associations_empty_and_missing()
    {
        var before = await Db.SnapshotAsync();

        // S1: active E1 and returned E3.
        var s1 = await Api.GetAsync($"/api/v1/students/{Ids.S1}/borrowings");
        Assert.Equal(HttpStatusCode.OK, s1.Status);
        var history = s1.Json<BorrowingDto[]>();
        Assert.Equal(2, history.Length);
        Assert.All(history, h =>
        {
            Assert.Equal(Ids.S1, h.StudentId);
            Assert.Equal("ST-100", h.StudentNumber);
        });

        var e1 = history.Single(h => h.EquipmentCode == "EQ-001");
        Assert.Equal("Active", e1.Status);
        Assert.Null(e1.ReturnedDate);
        Assert.Equal(D.AddDays(-9), e1.BorrowedDate);
        Assert.Equal(D.AddDays(-1), e1.ExpectedReturnDate);
        Assert.Equal(Ids.E1, e1.EquipmentId);

        var e3 = history.Single(h => h.EquipmentCode == "EQ-003");
        Assert.Equal("Returned", e3.Status);
        Assert.Equal(D.AddDays(-8), e3.BorrowedDate);
        Assert.Equal(D.AddDays(2), e3.ExpectedReturnDate);
        Assert.Equal(D.AddDays(-2), e3.ReturnedDate);
        Assert.Equal(Ids.E3, e3.EquipmentId);

        // S4: existing student, no history -> 200 [] (not 404).
        var s4 = await Api.GetAsync($"/api/v1/students/{Ids.S4}/borrowings");
        Assert.Equal(HttpStatusCode.OK, s4.Status);
        Assert.Equal("[]", s4.Body.Trim());

        // Missing student -> 404.
        var missing = await Api.GetAsync("/api/v1/students/999999/borrowings");
        Assert.Equal(HttpStatusCode.NotFound, missing.Status);
        Assert.Equal("student_not_found", missing.ErrorCode);

        // API-03 for existing and missing student.
        var student = await Api.GetAsync($"/api/v1/students/{Ids.S1}");
        Assert.Equal(HttpStatusCode.OK, student.Status);
        Assert.Equal("Ada Cruz", student.Json<StudentDto>().FullName);
        Assert.Equal(HttpStatusCode.NotFound, (await Api.GetAsync("/api/v1/students/999999")).Status);

        Assert.Equal(before, await Db.SnapshotAsync());
    }

    // ---------- TC6-U08 Equipment history (UC-08; API-07, API-16) ----------
    [Fact, Trait("TC6", "U08")]
    public async Task U08_Equipment_history_has_correct_relationships_empty_and_missing()
    {
        var before = await Db.SnapshotAsync();

        var e1 = await Api.GetAsync($"/api/v1/equipment/{Ids.E1}/borrowings");
        Assert.Equal(HttpStatusCode.OK, e1.Status);
        var e1Rows = e1.Json<BorrowingDto[]>();
        var e1Row = Assert.Single(e1Rows);
        Assert.Equal("Active", e1Row.Status);
        Assert.Equal(Ids.S1, e1Row.StudentId);
        Assert.Equal(Ids.E1, e1Row.EquipmentId);
        Assert.Equal("Ada Cruz", e1Row.StudentName);
        Assert.Equal("Camera", e1Row.EquipmentName);

        var e3 = await Api.GetAsync($"/api/v1/equipment/{Ids.E3}/borrowings");
        Assert.Equal(HttpStatusCode.OK, e3.Status);
        var e3Row = Assert.Single(e3.Json<BorrowingDto[]>());
        Assert.Equal("Returned", e3Row.Status);
        Assert.Equal(Ids.S1, e3Row.StudentId);
        Assert.Equal(Ids.E3, e3Row.EquipmentId);
        Assert.Equal(D.AddDays(-2), e3Row.ReturnedDate);

        var e2 = await Api.GetAsync($"/api/v1/equipment/{Ids.E2}/borrowings");
        Assert.Equal(HttpStatusCode.OK, e2.Status);
        Assert.Equal("[]", e2.Body.Trim());

        var missing = await Api.GetAsync("/api/v1/equipment/999999/borrowings");
        Assert.Equal(HttpStatusCode.NotFound, missing.Status);
        Assert.Equal("equipment_not_found", missing.ErrorCode);

        // API-07 existing and missing.
        var item = await Api.GetAsync($"/api/v1/equipment/{Ids.E1}");
        Assert.Equal(HttpStatusCode.OK, item.Status);
        Assert.False(item.Json<EquipmentDto>().IsAvailable);
        Assert.Equal(HttpStatusCode.NotFound, (await Api.GetAsync("/api/v1/equipment/999999")).Status);

        Assert.Equal(before, await Db.SnapshotAsync());
    }

    // ---------- TC6-U09 Search and ordering (UC-09; API-14) ----------
    [Fact, Trait("TC6", "U09")]
    public async Task U09_Search_filters_combinations_and_deterministic_ordering()
    {
        var before = await Db.SnapshotAsync();

        // Fixture rows: B1 E1/S1 Active, B2 E3/S1 Returned, B3 E4/S3 Active, B4 E5/S3 Active.
        var all = (await BorrowingsAsync()).ToDictionary(b => b.EquipmentCode!);
        int b1 = all["EQ-001"].Id, b2 = all["EQ-003"].Id, b3 = all["EQ-004"].Id, b4 = all["EQ-005"].Id;

        async Task<int[]> Q(string query) => (await BorrowingsAsync(query)).Select(b => b.Id).ToArray();

        // Default (All, borrowedDate, asc) and reset-to-default are identical.
        Assert.Equal(new[] { b1, b2, b3, b4 }, await Q(""));
        Assert.Equal(new[] { b1, b2, b3, b4 }, await Q("?status=All&sort=borrowedDate&direction=asc"));

        // Case-insensitive partial matches on each searchable field, with trimming.
        Assert.Equal(new[] { b1, b2 }, await Q("?search=ADA"));          // student name, upper case
        Assert.Equal(new[] { b1, b2 }, await Q("?search=cRuZ"));         // student name, mixed case
        Assert.Equal(new[] { b3, b4 }, await Q("?search=st-300"));       // student number
        Assert.Equal(new[] { b4 }, await Q("?search=MICRO"));            // equipment name
        Assert.Equal(new[] { b1 }, await Q("?search=%20%20cam%20"));     // trimmed

        // Status filters (case-insensitive value).
        Assert.Equal(new[] { b1, b3, b4 }, await Q("?status=Active"));
        Assert.Equal(new[] { b1, b3, b4 }, await Q("?status=active"));
        Assert.Equal(new[] { b2 }, await Q("?status=Returned"));

        // Sorting: equal dates (B3/B4 borrowed same day; B2/B3/B4 due same day) tie-break by ascending ID.
        Assert.Equal(new[] { b1, b2, b3, b4 }, await Q("?sort=borrowedDate&direction=asc"));
        Assert.Equal(new[] { b3, b4, b2, b1 }, await Q("?sort=borrowedDate&direction=desc"));
        Assert.Equal(new[] { b1, b2, b3, b4 }, await Q("?sort=expectedReturnDate&direction=asc"));
        Assert.Equal(new[] { b2, b3, b4, b1 }, await Q("?sort=expectedReturnDate&direction=desc"));

        // Combined criteria.
        Assert.Equal(new[] { b3, b4 }, await Q("?search=cara&status=Active&sort=expectedReturnDate&direction=desc"));
        Assert.Equal(new[] { b2 }, await Q("?search=ada&status=Returned"));
        Assert.Equal(new[] { b1 }, await Q("?search=ada&status=Active"));

        // No matches -> 200 [].
        var none = await Api.GetAsync("/api/v1/borrowings?search=zzz");
        Assert.Equal(HttpStatusCode.OK, none.Status);
        Assert.Equal("[]", none.Body.Trim());

        Assert.Equal(before, await Db.SnapshotAsync());
    }
}
