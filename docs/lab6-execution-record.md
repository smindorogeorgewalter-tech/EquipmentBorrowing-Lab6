# Lab 6 Test Execution Record

## Implementation baseline

| Field | Record |
|---|---|
| Authentic Lab 5 baseline | Existing `lab5-submitted` tag resolves to `d1b19859e40078ea69f37a7daf45898049fab5de` (verified in the local Git repository). |
| Lab 6 test project | `tests/EquipmentBorrowing.Tests`, xUnit, real `WebApplicationFactory<Program>` HTTP pipeline and PostgreSQL. |
| Disposable database | `equipmentborrow_lab6`, connection from `EQUIPMENTBORROWING_TEST_DB_CONNECTION`; the harness rejects database names without `lab6` or `test`. |
| Fixture and clock | Raw SQL S1–S4/E1–E7 fixture, independently reset per test; fixed local D = 2026-11-10 and injected `TimeProvider`. |
| Fresh-state verification | New non-pooled Npgsql connections for database readbacks. |
| Final Lab 6 commit/tag | To be recorded as `lab6-submitted` after the review and commit. |

## Automated run

| Field | Observed result |
|---|---|
| Date | 2026-11-30 |
| Command | `dotnet test tests/EquipmentBorrowing.Tests/EquipmentBorrowing.Tests.csproj --no-restore` |
| Result | 24 passed, 0 failed, 0 skipped; approximately 9 seconds. |
| Coverage | TC6-U01–U09, TC6-U12–U16, TC6-E01–E08; E07 is split into three methods and E08 includes the automated fresh-connection portion. |
| Result evidence | Command output was observed during this Codex session; no standalone test-run transcript was saved. The case-to-test mapping is in [`lab6-traceability.md`](lab6-traceability.md). |

## Scenario results

| Case | Test / method | Expected / observed summary | Status | Evidence |
|---|---|---|---|---|
| U01 | `ReadUseCaseTests` | Exact catalog and empty result; unchanged state | Passed | Test assertions and run above |
| U02 | `ReadUseCaseTests` | Available filter includes E2/E3/E6/E7 and then empty result | Passed | Test assertions and run above |
| U03 | `BorrowingWorkflowTests` | 201, Location/GET, persisted S4/E2 record | Passed | Test assertions and run above |
| U04 | `ReadUseCaseTests` | Exact active borrowing records; returned E3 excluded | Passed | Test assertions and run above |
| U05 | `BorrowingWorkflowTests` | Return retains identity, date D, repeat return 409 | Passed | Test assertions and run above |
| U06 | `BorrowingWorkflowTests` | Two-item checkout persists both records atomically | Passed | Test assertions and run above |
| U07 | `ReadUseCaseTests` | Student histories, empty and missing handling | Passed | Test assertions and run above |
| U08 | `ReadUseCaseTests` | Equipment histories, empty and missing handling | Passed | Test assertions and run above |
| U09 | `ReadUseCaseTests` | Search, status filters, combinations, deterministic ordering | Passed | Test assertions and run above |
| U12 | `RegistrationAndMaintenanceTests` | Student create, Location/GET, defaults and persistence | Passed | Test assertions and run above |
| U13 | `RegistrationAndMaintenanceTests` | Search/update; identity and borrowing relationships retained | Passed | Test assertions and run above |
| U14 | `RegistrationAndMaintenanceTests` | Restrict, reject issue, allow return, re-enable and issue | Passed | Test assertions and run above |
| U15 | `RegistrationAndMaintenanceTests` | Equipment create, available default and duplicate conflict | Passed | Test assertions and run above |
| U16 | `RegistrationAndMaintenanceTests` | Equipment edit preserves availability and history | Passed | Test assertions and run above |
| E01 | `ConstraintAndRollbackTests` | Normalized API conflicts and PostgreSQL unique violations | Passed | SQLSTATE 23505 assertions and run above |
| E02 | `BoundaryAndProtocolTests` | Exact borrowing limits and atomic over-limit rejection | Passed | Test assertions and run above |
| E03 | `BoundaryAndProtocolTests` | Malformed/protocol/business errors and no writes | Passed | Test assertions and run above |
| E04 | `ConstraintAndRollbackTests` | Injected failure after successful save; safe 500 and rollback | Passed | Test assertions and run above |
| E05 | `ConstraintAndRollbackTests` | Stale conflict, rollback of other item and database rejection | Passed | SQLSTATE 23505 assertions and run above |
| E06 | `BoundaryAndProtocolTests` | Optional nulls, invalid fields and protected availability | Passed | Test assertions and run above |
| E07 | `TransportOutcomeTests` | No response, safe 500, lost acknowledgement/no retry/fresh read | Passed | Test assertions and run above |
| E08 automated | `TransportOutcomeTests` | Created state persists through disposed request context and new connection | Passed | Test assertions and run above |
| E08 restart | Supervised manual API restart | Borrowing ID 5 remained Active after restart | Passed | [`01-api-restart-borrowing-id5.png`](screenshots/lab6/01-api-restart-borrowing-id5.png) |
| MA6-01 | Supervised manual desktop check | User reported responsive during delay; distinct unreachable and HTTP 500 messages; loading state not confirmed | Partial | Screenshots 04–06 in `docs/screenshots/lab6/`; no loading-interval screenshot was captured. |
| MA6-02 | API + independent PowerShell + desktop | API-only creation, OpenAPI route and desktop refresh | Passed | Screenshots 02–03 in `docs/screenshots/lab6/`; desktop source inspection recorded in `lab6-test-status.md`. |

## Notes and limitations

- E07a uses a transport fake to test client behavior. E07c sends the mutation to the real API and drops the response after commit; fresh PostgreSQL reads establish the observed persisted state, while the fake itself only simulates lost acknowledgement.
- E08's automated method is not an operating-system process restart. The separate supervised manual restart above provides that evidence.
- The temporary MA6-01 response delay and forced-500 switch were removed after the manual check; neither is present in the submitted source.
- The final Lab 6 revision is identified by the `lab6-submitted` Git tag.
