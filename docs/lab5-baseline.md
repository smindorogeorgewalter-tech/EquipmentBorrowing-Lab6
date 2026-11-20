# Activity 5 Baseline Record

## Activity 4 source snapshot

- Source archive: user-supplied `DAD/Brillo&Mindoro_Act4_Submission.zip`.
- Git branch in the archive: `activity4-postgresql`.
- Archive HEAD used as baseline: `6e2d90d96f02566fbb06e38232c97f4f9f3ba8aa` (`Include documentation, SQL verification scripts, and evidence`). The archive includes the Git object database and branch refs, so this hash can be verified locally.
- The user identified the archive as their previous Activity 4 work. The archive contains no instructor receipt or separate submitted-tag proof. The hash above is therefore recorded as the supplied baseline snapshot; no `lab4-submitted` tag has been invented.

## Before / after boundary

- Before: `EquipmentBorrowing.Desktop` composed Application services and EF Core/PostgreSQL repositories directly at startup. Desktop owned migrations/seed startup and did not have an HTTP boundary.
- After: `EquipmentBorrowing.Api` hosts `/api/v1`, maps JSON contracts, applies validation and safe errors, and coordinates Application services with Infrastructure repositories inside transaction scopes. `EquipmentBorrowing.Desktop` references only `EquipmentBorrowing.Contracts` for application data and calls the API through `EquipmentBorrowingApiClient` using asynchronous HTTP.
- Current flow: Avalonia View -> ViewModel -> API client -> API route -> Application/domain -> repository -> PostgreSQL.

## Migration / refactoring

- Preserved the Activity 4 PostgreSQL migrations and repository/domain relationships.
- Added `20261120150000_AddReturnedDate` so new returns persist their actual local calendar return date. Historical returned rows cannot recover that field because Activity 4 did not store it; existing values remain null rather than being guessed.
- Added shared JSON contracts and API read projections. The desktop was migrated from direct repository and service use to HTTP, and no database references remain in its project file.
- Added PostgreSQL row-locking for the student, equipment, and borrowing rows involved in checkout/return. Multi-item checkout uses a single database transaction and deterministic lock ordering.

## Reproduction / final revision

- Setup, API URL, clock override, migration, and fixture reset steps: [`../README.md`](../README.md#3-local-setup).
- Endpoint contract: [`api-contract.md`](api-contract.md) and the served OpenAPI document.
- Traceability matrix: [`lab5-traceability.md`](lab5-traceability.md).
- T01-T08 execution and evidence status: [`lab5-acceptance-record.md`](lab5-acceptance-record.md).
- Completed source revision: Git tag `lab5-submitted`; use `git rev-parse 'lab5-submitted^{commit}'` to resolve the final commit hash.
