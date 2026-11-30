# Lab 6 Requirements Traceability

## Use-case coverage

All listed automated cases were implemented with enabled assertions and passed in the 24-test run recorded in [`lab6-execution-record.md`](lab6-execution-record.md). Manual outcomes and limits are in [`lab6-test-status.md`](lab6-test-status.md).

| Use case | Required traceability | Implemented test(s) | Result |
|---|---|---|---|
| UC-01 Catalog | BR-05–07, 10, 19; API-01 | U01, E07 | Passed |
| UC-02 Available filtering | BR-10, 19; API-01 | U02 | Passed |
| UC-03 Single borrowing | BR-08–11, 14–16, 19; API-10, 13 | U03, E02, E03, E05, E07, E08 | Passed |
| UC-04 Active borrowings | BR-14, 19; API-14 | U04, U09 | Passed |
| UC-05 Return and history | BR-10, 13–14, 19; API-12, 13 | U05, U14, E08 | Passed |
| UC-06 Multi-item checkout | BR-08–12, 14–16, 19; API-11 | U06, E02–E05, E07 | Passed |
| UC-07 Student history | BR-14, 19; API-03, 15 | U07 | Passed |
| UC-08 Equipment history | BR-14, 19; API-07, 16 | U08, U16 | Passed |
| UC-09 Search and ordering | BR-17, 19; API-14 | U09, E03 | Passed |
| UC-12 Register student | BR-01–02, 16, 19; API-03, 04 | U12, E01, E08 | Passed |
| UC-13 Update student | BR-01–03, 14, 16, 19; API-02, 03, 05, 15 | U13, E01, E06 | Passed |
| UC-14 Eligibility | BR-04, 08, 13–14, 19; API-06, 10, 12 | U14 | Passed |
| UC-15 Register equipment | BR-05–06, 10, 16, 19; API-07, 08 | U15, E01, E08 | Passed |
| UC-16 Update equipment | BR-05–07, 10, 14, 16, 19; API-07, 09, 16 | U16, E01, E06 | Passed |

## Automated scenario implementation

| Scenario | Test implementation | Result |
|---|---|---|
| TC6-U01, U02, U04, U07, U08, U09 | `tests/EquipmentBorrowing.Tests/Lab6/ReadUseCaseTests.cs` | Passed |
| TC6-U03, U05, U06 | `tests/EquipmentBorrowing.Tests/Lab6/BorrowingWorkflowTests.cs` | Passed |
| TC6-U12–U16 | `tests/EquipmentBorrowing.Tests/Lab6/RegistrationAndMaintenanceTests.cs` | Passed |
| TC6-E01, E04, E05 | `tests/EquipmentBorrowing.Tests/Lab6/ConstraintAndRollbackTests.cs` | Passed |
| TC6-E02, E03, E06 | `tests/EquipmentBorrowing.Tests/Lab6/BoundaryAndProtocolTests.cs` | Passed |
| TC6-E07a, E07b, E07c and automated E08 | `tests/EquipmentBorrowing.Tests/Lab6/TransportOutcomeTests.cs` | Passed |

## API contract coverage

| API contract | Real HTTP scenario(s) |
|---|---|
| API-01 | U01, U02 |
| API-02 | U13 |
| API-03 | U07, U12, U13 |
| API-04 | U12, E01 |
| API-05 | U13, E01, E06 |
| API-06 | U14 |
| API-07 | U08, U15, U16 |
| API-08 | U15, E01 |
| API-09 | U16, E01, E06 |
| API-10 | U03, U14, E02, E03, E05, E07, E08 |
| API-11 | U06, E02, E03, E04, E05, E07 |
| API-12 | U05, U14, E08 |
| API-13 | U03, U05, E08 |
| API-14 | U04, U09, E03 |
| API-15 | U07, U13 |
| API-16 | U08, U16 |

## Manual acceptance

| Check | Result | Evidence |
|---|---|---|
| TC6-E08 process restart | Passed | [`docs/screenshots/lab6/01-api-restart-borrowing-id5.png`](screenshots/lab6/01-api-restart-borrowing-id5.png) |
| MA6-01 responsiveness, unreachable API, HTTP 500 | Partial; no-response and HTTP 500 handling passed, loading state not confirmed | [`docs/lab6-test-status.md`](lab6-test-status.md) and screenshots 04–06 in `docs/screenshots/lab6/`; responsiveness during the delay was reported by the user, but the loading state was not captured or confirmed. |
| MA6-02 independent API, OpenAPI, desktop synchronization | Passed | Screenshots 02–03 in `docs/screenshots/lab6/`; desktop source inspection confirmed no database-context/provider references. |
