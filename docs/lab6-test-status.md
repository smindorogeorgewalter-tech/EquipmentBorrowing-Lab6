# Lab 6 Verification Status

## Automated execution

Run on 2026-11-30 against the disposable PostgreSQL database configured by `EQUIPMENTBORROWING_TEST_DB_CONNECTION`:

```text
dotnet test tests/EquipmentBorrowing.Tests/EquipmentBorrowing.Tests.csproj --no-restore
Passed: 24; Failed: 0; Skipped: 0
```

The project uses the real ASP.NET Core pipeline through `WebApplicationFactory<Program>`. Database reads for persistence and unchanged-state assertions open independent, non-pooled PostgreSQL connections. Each test resets the controlled S1-S4/E1-E7 fixture. Fixed local date: D = 2026-11-10.

| Objective | Test implementation | Observed execution |
|---|---|---|
| TC6-U01, U02, U04, U07, U08, U09 | `ReadUseCaseTests` | Passed |
| TC6-U03, U05, U06 | `BorrowingWorkflowTests` | Passed |
| TC6-U12, U13, U14, U15, U16 | `RegistrationAndMaintenanceTests` | Passed |
| TC6-E02, E03, E06 | `BoundaryAndProtocolTests` | Passed |
| TC6-E01, E04, E05 | `ConstraintAndRollbackTests` | Passed |
| TC6-E07a, E07b, E07c | `TransportOutcomeTests` | Passed |
| TC6-E08 fresh-connection portion | `TransportOutcomeTests` | Passed |

The E04 fault is injected by a `SaveChangesInterceptor` after PostgreSQL reports a successful save while the request transaction is still open. The response is a safe 500 and a new connection sees the unchanged baseline. E01 and E05 bypass the API for duplicate inserts and assert PostgreSQL SQLSTATE 23505. E07a uses a fake handler to test the desktop client's no-response behavior. E07b uses the real API and injected server fault. E07c executes and commits through the real API, then deliberately drops its response; the test verifies one client call and checks the committed state through fresh PostgreSQL connections. The E07c transport double proves client behavior; the actual database state is independently verified.

## Evidence still required

| Check | Status | Evidence |
|---|---|---|
| TC6-E08 actual API process restart | Passed | User created borrowing ID 5 for ST-400/EQ-002, stopped and restarted the API, then retrieved ID 5 through `GET /api/v1/borrowings/5`. It remained Active with expected return date 2026-11-12. Screenshot: `docs/screenshots/lab6/01-api-restart-borrowing-id5.png`. Automated E08 separately verifies fresh-connection persistence. |
| MA6-01 desktop responsiveness | Partial; error handling verified, loading state not evidenced | User reported the desktop remained interactive during the temporary 10-second equipment-list delay, but the loading interval and loading state were not captured or confirmed. After the API stopped, the desktop showed `The API could not be reached. No HTTP response arrived.` Screenshot: `docs/screenshots/lab6/04-desktop-unreachable-api.png`. With `MA6_FORCE_500=1`, the API log recorded HTTP 500 and the desktop showed `The API returned a server error: The server could not complete the request. Check service health and logs.` Screenshots: `docs/screenshots/lab6/05-api-controlled-http500-log.png` and `docs/screenshots/lab6/06-desktop-http500-message.png`. Temporary delay and fault switch have been removed from the project source. |
| MA6-02 independent API and synchronization | Passed | API created EQ-008 through PowerShell while the desktop was closed; the desktop then showed EQ-008. Screenshots: `docs/screenshots/lab6/02-desktop-equipment-eq008.png` and `docs/screenshots/lab6/03-openapi-equipment-route.png`. Source inspection found no DbContext, Entity Framework, or Npgsql references in `src/EquipmentBorrowing.Desktop`. |

The test runner's 24 passing automated methods do not cover the manual checks; E08 and MA6-02 results above are based on the separately recorded user observations and evidence. MA6-01's no-response and HTTP 500 handling passed, while its loading-state observation remains incomplete.
