using System.Net;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Tests.Infrastructure;
using Xunit;

namespace EquipmentBorrowing.Tests.Lab6;

/// <summary>Write scenarios: TC6-U03 (single borrow), U05 (return and history), U06 (atomic multi-item).</summary>
[Collection(ApiCollection.Name)]
public sealed class BorrowingWorkflowTests : ApiTestBase
{
    public BorrowingWorkflowTests(ApiHarness harness) : base(harness) { }

    // ---------- TC6-U03 Single borrowing (UC-03; API-10, API-13) ----------
    [Fact, Trait("TC6", "U03")]
    public async Task U03_Single_borrowing_returns_201_Location_and_persists_active_record()
    {
        var rowsBefore = await Db.BorrowingRowsAsync();

        var created = await Api.PostAsync("/api/v1/borrowings",
            new CreateBorrowingRequest(Ids.S4, Ids.E2, D.AddDays(2)));

        Assert.Equal(HttpStatusCode.Created, created.Status);
        var dto = created.Json<BorrowingDto>();
        Assert.True(dto.Id > 0);
        Assert.Equal(Ids.S4, dto.StudentId);
        Assert.Equal(Ids.E2, dto.EquipmentId);
        Assert.Equal(D, dto.BorrowedDate);
        Assert.Equal(D.AddDays(2), dto.ExpectedReturnDate);
        Assert.Equal("Active", dto.Status);
        Assert.Null(dto.ReturnedDate);

        Assert.NotNull(created.Location);
        Assert.EndsWith($"/api/v1/borrowings/{dto.Id}", created.Location!.ToString());

        // Follow Location (API-13).
        var fetched = await Api.GetAsync(created.Location.ToString());
        Assert.Equal(HttpStatusCode.OK, fetched.Status);
        var read = fetched.Json<BorrowingDto>();
        Assert.Equal(dto.Id, read.Id);
        Assert.Equal("Active", read.Status);
        Assert.Equal("ST-400", read.StudentNumber);
        Assert.Equal("EQ-002", read.EquipmentCode);

        // Fresh, independent PostgreSQL read-back.
        var rowsAfter = await Db.BorrowingRowsAsync();
        var added = Assert.Single(rowsAfter, r => r.Id == dto.Id);
        Assert.Equal(new BorrowingRow(dto.Id, "ST-400", "EQ-002", "Active", D.AddDays(2), null), added);
        Assert.Equal(rowsBefore.Count + 1, rowsAfter.Count);
        Assert.Equal(rowsBefore, rowsAfter.Where(r => r.Id != dto.Id).ToList()); // no unrelated row changed
        Assert.False(await Db.EquipmentAvailableAsync("EQ-002"));
        Assert.Equal(1, await Db.StudentActiveCountAsync("ST-400"));
    }

    // ---------- TC6-U05 Return and history (UC-05; API-12, API-13) ----------
    [Fact, Trait("TC6", "U05")]
    public async Task U05_Return_transitions_record_keeps_identity_and_repeat_is_409_without_change()
    {
        var history = (await Api.GetAsync($"/api/v1/students/{Ids.S1}/borrowings")).Json<BorrowingDto[]>();
        var original = history.Single(h => h.EquipmentCode == "EQ-001");
        Assert.Equal("Active", original.Status);
        var rowCountBefore = await Db.CountAsync("Borrowings");

        // First return.
        var returned = await Api.PostRawAsync($"/api/v1/borrowings/{original.Id}/return", "{}");
        Assert.Equal(HttpStatusCode.OK, returned.Status);
        var dto = returned.Json<BorrowingDto>();
        Assert.Equal(original.Id, dto.Id);                       // same record, not a new one
        Assert.Equal(original.StudentId, dto.StudentId);
        Assert.Equal(original.EquipmentId, dto.EquipmentId);
        Assert.Equal(original.BorrowedDate, dto.BorrowedDate);   // original dates preserved
        Assert.Equal(original.ExpectedReturnDate, dto.ExpectedReturnDate);
        Assert.Equal("Returned", dto.Status);
        Assert.Equal(D, dto.ReturnedDate);

        // GET shows the same transition.
        var fetched = await Api.GetAsync($"/api/v1/borrowings/{original.Id}");
        Assert.Equal(HttpStatusCode.OK, fetched.Status);
        Assert.Equal("Returned", fetched.Json<BorrowingDto>().Status);

        // Fresh DB state: record retained, returned, dated D; item available; student count decremented.
        var row = Assert.Single(await Db.BorrowingRowsAsync(), r => r.Id == original.Id);
        Assert.Equal(new BorrowingRow(original.Id, "ST-100", "EQ-001", "Returned", D.AddDays(-1), D), row);
        Assert.Equal(rowCountBefore, await Db.CountAsync("Borrowings"));
        Assert.True(await Db.EquipmentAvailableAsync("EQ-001"));
        Assert.Equal(0, await Db.StudentActiveCountAsync("ST-100"));

        // Repeat return -> 409, state unchanged.
        var afterFirst = await Db.SnapshotAsync();
        var repeat = await Api.PostRawAsync($"/api/v1/borrowings/{original.Id}/return", "{}");
        Assert.Equal(HttpStatusCode.Conflict, repeat.Status);
        Assert.Equal("already_returned", repeat.ErrorCode);
        Assert.Equal(afterFirst, await Db.SnapshotAsync());
    }

    // ---------- TC6-U06 Atomic multi-item success (UC-06; API-11) ----------
    [Fact, Trait("TC6", "U06")]
    public async Task U06_Checkout_of_two_items_creates_two_records_and_marks_both_unavailable()
    {
        var rowsBefore = await Db.BorrowingRowsAsync();

        var response = await Api.PostAsync("/api/v1/checkout-requests",
            new CheckoutRequest(Ids.S4, new[] { Ids.E2, Ids.E6 }, D.AddDays(2)));

        Assert.Equal(HttpStatusCode.Created, response.Status);
        var borrowings = response.Json<CheckoutResponse>().Borrowings;
        Assert.Equal(2, borrowings.Count);
        Assert.Equal(2, borrowings.Select(b => b.Id).Distinct().Count());
        Assert.Equal(new[] { Ids.E2, Ids.E6 }, borrowings.Select(b => b.EquipmentId).ToArray());
        Assert.All(borrowings, b =>
        {
            Assert.Equal(Ids.S4, b.StudentId);
            Assert.Equal("Active", b.Status);
            Assert.Equal(D, b.BorrowedDate);
            Assert.Equal(D.AddDays(2), b.ExpectedReturnDate);
        });
        Assert.Equal(new[] { "EQ-002", "EQ-006" }, borrowings.Select(b => b.EquipmentCode).ToArray());

        // Fresh DB: both records, both items unavailable, student count 2, nothing else changed.
        var rowsAfter = await Db.BorrowingRowsAsync();
        var newIds = borrowings.Select(b => b.Id).ToHashSet();
        var added = rowsAfter.Where(r => newIds.Contains(r.Id)).ToList();
        Assert.Equal(2, added.Count);
        Assert.All(added, r =>
        {
            Assert.Equal("ST-400", r.StudentNumber);
            Assert.Equal("Active", r.Status);
            Assert.Equal(D.AddDays(2), r.ExpectedReturnDate);
            Assert.Null(r.ReturnedDate);
        });
        Assert.Equal(new[] { "EQ-002", "EQ-006" }, added.Select(r => r.EquipmentCode).OrderBy(c => c).ToArray());
        Assert.False(await Db.EquipmentAvailableAsync("EQ-002"));
        Assert.False(await Db.EquipmentAvailableAsync("EQ-006"));
        Assert.Equal(2, await Db.StudentActiveCountAsync("ST-400"));
        Assert.Equal(rowsBefore, rowsAfter.Where(r => !newIds.Contains(r.Id)).ToList());
    }
}
