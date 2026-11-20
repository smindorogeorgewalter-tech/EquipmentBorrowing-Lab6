# Activity 5 Acceptance Record

## Execution context

- Authors: Aidrian Wyn M. Brillo (2023303534) and George Walter Mindoro (2022304036).
- Date: 2026-11-20 (Asia/Singapore).
- Baseline source: the supplied Activity 4 archive's `activity4-postgresql` HEAD, `6e2d90d96f02566fbb06e38232c97f4f9f3ba8aa`.
- Environment: .NET SDK 10.0.400; local PostgreSQL service was detected, but no `EQUIPMENTBORROWING_DB_CONNECTION` was available in the execution process. The API/database acceptance cases below were therefore not executed against PostgreSQL.
- `dotnet build EquipmentBorrowing.slnx --no-restore`: passed on 2026-11-20 after restoring dependencies.
- API smoke outside T01-T08: `/healthz` returned 200; `/openapi/v1.json` returned 200 with 16 operations across 11 paths; `GET /api/v1/equipment` returned HTTP 500 with only `{ "code": "server_error", "message": "The server could not complete the request. Check service health and logs." }` because the database connection environment variable was unset. This is a configuration smoke result, not evidence of database failure handling or a passing acceptance case.
- No T01-T08 result is claimed from the compile. Use a disposable database named `equipmentborrow_lab5`, apply migrations, execute [`reset_lab5_dataset.sql`](reset_lab5_dataset.sql) before each test, use IDs returned by the API, and record the actual PostgreSQL before/after query output before changing any status to Pass or Fail.

## Test execution record

### T01

- Expected: independent API reads, correct arrays/objects, empty/missing behavior, 404 unknown route, 405 wrong method, accurate OpenAPI.
- Observed: Not run. A PostgreSQL connection string was not configured; API/database responses could not be obtained. The OpenAPI document is included at `/openapi/v1.json` and `src/EquipmentBorrowing.Api/openapi.json`, but retrieval was not recorded as T01 evidence.
- Pass/fail: Not run.
- Issue / diagnosis: execution environment had no configured disposable PostgreSQL connection.
- Correction: added versioned API routes and a machine-readable OpenAPI document.
- Retest: Not run; complete T01 against the disposable fixture.
- Evidence reference: none captured.

### T02

- Expected: student create/edit/eligibility changes, duplicate/blank rejection, persisted history and changes across restart.
- Observed: Not run; no disposable database connection was configured.
- Pass/fail: Not run.
- Issue / diagnosis: PostgreSQL API workflow could not be exercised.
- Correction: API validation, normalized identifier uniqueness, patch no-op, and repository persistence paths were implemented.
- Retest: Not run; capture HTTP requests, fresh SQL reads, and restart readback.
- Evidence reference: none captured.

### T03

- Expected: equipment create/edit, duplicate and blank rejection, protected availability, and history preservation.
- Observed: Not run; no disposable database connection was configured.
- Pass/fail: Not run.
- Issue / diagnosis: PostgreSQL API workflow could not be exercised.
- Correction: API input rejects protected fields; server owns availability; normalized unique equipment code remains database-constrained.
- Retest: Not run; capture HTTP requests and fresh SQL reads.
- Evidence reference: none captured.

### T04

- Expected: single borrow and return; validation, missing reference, ineligible/unavailable conflicts, repeated return conflict, and restart persistence.
- Observed: Not run; no disposable database connection was configured.
- Pass/fail: Not run.
- Issue / diagnosis: PostgreSQL API workflow could not be exercised.
- Correction: borrow and return use transaction-scoped row locks and server dates.
- Retest: Not run; capture each response and SQL availability/history read before and after restart.
- Evidence reference: none captured.

### T05

- Expected: multi-item success, three-item limit, invalid request rejection, and all-or-nothing rollback after a controlled failure.
- Observed: Not run; no disposable database connection or fault-injection run was available.
- Pass/fail: Not run.
- Issue / diagnosis: transaction outcomes require an isolated PostgreSQL database and fresh SQL reads.
- Correction: the checkout endpoint locks the student and equipment rows in stable order and commits within one EF transaction.
- Retest: Not run; use a safe disposable-database fault seam, capture the failure point, and compare fresh before/after SQL state.
- Evidence reference: none captured.

### T06

- Expected: student/equipment history, case-insensitive search, status filters, sorting, combined filters, empty and invalid results.
- Observed: Not run; no disposable database connection was configured.
- Pass/fail: Not run.
- Issue / diagnosis: relational query output could not be obtained.
- Correction: added projected, no-tracking history/search queries with stable ID tie-breaking.
- Retest: Not run; capture request/response bodies against the fixture.
- Evidence reference: none captured.

### T07

- Expected: API works without the desktop; Avalonia uses asynchronous HTTP for registration/edit, borrow/return, refresh, and history; no database reference in Desktop.
- Observed: solution build passed. Live HTTP and Avalonia demonstration were Not run because PostgreSQL was not configured. Source inspection shows Desktop references only Contracts for application data and uses `EquipmentBorrowingApiClient`.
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
