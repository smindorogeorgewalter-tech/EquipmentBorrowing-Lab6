# Activity 5 Acceptance Record

## Execution context

- Authors: Aidrian Wyn M. Brillo (2023303534) and George Walter Mindoro (2022304036).
- Date: 2026-11-20 (Asia/Singapore).
- Baseline source: the supplied Activity 4 archive's `activity4-postgresql` HEAD, `6e2d90d96f02566fbb06e38232c97f4f9f3ba8aa`.
- Environment: .NET SDK 10.0.400. The process initially had no `EQUIPMENTBORROWING_DB_CONNECTION`. A temporary PostgreSQL 18 cluster was later created on loopback port 55432, then stopped. The acceptance schema was assembled from committed migration definitions because a temporary EF migration helper was blocked by Windows Application Control; applying migrations through EF was not verified.
- `dotnet build EquipmentBorrowing.slnx --no-restore -m:1`: passed on 2026-11-20 with zero warnings and errors after the query fix.
- Initial API smoke without a database connection: `/healthz` returned 200; `/openapi/v1.json` returned 200 with 16 operations across 11 paths; `GET /api/v1/equipment` returned the safe HTTP 500 body because the connection environment variable was unset. This was a configuration smoke, not a failure/recovery acceptance test.
- Follow-up database-backed partial smoke before the final query fix: `GET /api/v1/equipment` returned 200 with 7 items; `GET /api/v1/students` returned 200 with 4 students; borrowing history returned safe HTTP 500. Logs showed EF Core could not translate ordering through the `BorrowingDetails` projection. `BorrowingQueries.SearchAsync` was changed to order entity columns before projecting. The serialized solution build then passed, but Windows Application Control blocked loading rebuilt `EquipmentBorrowing.Infrastructure.dll` (0x800711C7), so the fix could not be rechecked live. Other partial checks returned 404 for a missing student and unknown route, 405 for a wrong method, and 200 for OpenAPI. No full T01-T08 case is claimed as passed.
- For final acceptance, use a disposable database named `equipmentborrow_lab5`, apply migrations with EF, execute [`reset_lab5_dataset.sql`](reset_lab5_dataset.sql) before each test, use IDs returned by the API, capture fresh PostgreSQL before/after output, and rerun history checks before changing any status to Pass or Fail.

## Test execution record

### T01

- Expected: independent API reads, correct arrays/objects, empty/missing behavior, 404 unknown route, 405 wrong method, accurate OpenAPI.
- Observed: Not run as a complete case. Partial smoke returned equipment and student arrays (200; 7 and 4 rows), missing student and unknown route 404, wrong method 405, and OpenAPI 200. Borrowing history returned 500 from an untranslatable sort; the query was fixed, but a live recheck was blocked by Windows Application Control.
- Pass/fail: Not run.
- Issue / diagnosis: EF Core could not translate ordering through the projected details record.
- Correction: moved history search, filters, and sort over entity columns before DTO projection.
- Retest: Not run; rerun after the local application-control restriction is resolved.
- Evidence reference: partial output was not saved as a durable transcript.

### T02

- Expected: student create/edit/eligibility changes, duplicate/blank rejection, persisted history and changes across restart.
- Observed: Not run; only read-only smoke requests were made before the rebuilt API was blocked by Windows Application Control.
- Pass/fail: Not run.
- Issue / diagnosis: create, update, duplicate, and eligibility workflows were not exercised before runtime execution was blocked.
- Correction: API validation, normalized identifier uniqueness, patch no-op, and repository persistence paths were implemented.
- Retest: Not run; capture HTTP requests, fresh SQL reads, and restart readback.
- Evidence reference: none captured.

### T03

- Expected: equipment create/edit, duplicate and blank rejection, protected availability, and history preservation.
- Observed: Not run; no equipment CRUD requests were made before runtime execution was blocked.
- Pass/fail: Not run.
- Issue / diagnosis: create, update, duplicate, protected-field, and history-preservation workflows were not exercised.
- Correction: API input rejects protected fields; server owns availability; normalized unique equipment code remains database-constrained.
- Retest: Not run; capture HTTP requests and fresh SQL reads.
- Evidence reference: none captured.

### T04

- Expected: single borrow and return; validation, missing reference, ineligible/unavailable conflicts, repeated return conflict, and restart persistence.
- Observed: Not run; no borrow or return mutation requests were made before runtime execution was blocked.
- Pass/fail: Not run.
- Issue / diagnosis: borrow/return and restart-persistence workflows were not exercised.
- Correction: borrow and return use transaction-scoped row locks and server dates.
- Retest: Not run; capture each response and SQL availability/history read before and after restart.
- Evidence reference: none captured.

### T05

- Expected: multi-item success, three-item limit, invalid request rejection, and all-or-nothing rollback after a controlled failure.
- Observed: Not run; no checkout-request mutations or fault-injection runs were performed.
- Pass/fail: Not run.
- Issue / diagnosis: transaction rollback and limit behavior need live execution plus fresh SQL reads.
- Correction: the checkout endpoint locks the student and equipment rows in stable order and commits within one EF transaction.
- Retest: Not run; use the disposable fixture, capture the failure point, and compare fresh before/after SQL state.
- Evidence reference: none captured.

### T06

- Expected: student/equipment history, case-insensitive search, status filters, sorting, combined filters, empty and invalid results.
- Observed: Not run as a complete case. The history-list smoke failed before the query fix; the fixed query was not live-retested because Application Control blocked the rebuilt assembly.
- Pass/fail: Not run.
- Issue / diagnosis: search, filters, and sorting were not completed against the fixture.
- Correction: added projected, no-tracking history/search queries with stable ID tie-breaking.
- Retest: Not run; capture request/response bodies against the fixture after the runtime restriction is resolved.
- Evidence reference: none captured.

### T07

- Expected: API works without the desktop; Avalonia uses asynchronous HTTP for registration/edit, borrow/return, refresh, and history; no database reference in Desktop.
- Observed: solution build passed. Live HTTP and Avalonia demonstration were Not run because the rebuilt API assembly was blocked by Windows Application Control. Source inspection shows Desktop references only Contracts for application data and uses `EquipmentBorrowingApiClient`.
- Pass/fail: Not run.
- Issue / diagnosis: a build is not the required independent API/UI demonstration.
- Correction: migrated desktop ViewModels to the HTTP client and removed Application/Infrastructure project references from Desktop.
- Retest: Not run; capture one API-alone request, UI actions, independent mutation/refresh, and project-reference/code walkthrough.
- Evidence reference: [`EquipmentBorrowing.Desktop.csproj`](../src/EquipmentBorrowing.Desktop/EquipmentBorrowing.Desktop.csproj), [`EquipmentBorrowingApiClient.cs`](../src/EquipmentBorrowing.Desktop/Services/EquipmentBorrowingApiClient.cs).

### T08

- Expected: distinguish no HTTP response from a received safe 500, restore service, and verify saved data through restart.
- Observed: Not run; database failure/recovery and desktop behavior were not exercised.
- Pass/fail: Not run.
- Issue / diagnosis: requires a controlled local API/database configuration.
- Correction: API exception handling returns safe JSON 500 bodies; desktop exceptions distinguish unreachable API from HTTP 500 and avoid automatic mutation retries.
- Retest: Not run; capture transport failure, received 500, recovery, logs without secrets, and fresh SQL state.
- Evidence reference: [`ApiExceptionMiddleware.cs`](../src/EquipmentBorrowing.Api/ApiExceptionMiddleware.cs), [`EquipmentBorrowingApiClient.cs`](../src/EquipmentBorrowing.Desktop/Services/EquipmentBorrowingApiClient.cs).
