# Lab 6 test project

Real ASP.NET Core pipeline (`WebApplicationFactory<Program>`) over a **disposable PostgreSQL** database.
No SQLite, no EF Core InMemory. Fixture S1-S4 / E1-E7 is reseeded before **every** test; xUnit parallelism is off.
Fixed local date **D = 2026-11-10** (`TestData.D`), injected as the API's `TimeProvider`.

## Setup (PowerShell)

```powershell
psql -U postgres -c "CREATE DATABASE equipmentborrow_lab6;"
# Keep credentials OUT of the repository: set only in your shell / user environment.
$env:EQUIPMENTBORROWING_TEST_DB_CONNECTION = "Host=localhost;Port=5432;Database=equipmentborrow_lab6;Username=postgres;Password=YOUR_PASSWORD"
dotnet test tests/EquipmentBorrowing.Tests
```

The harness refuses to run unless the database name contains `lab6` or `test`. It applies the EF migrations itself.
Filter one scenario: `dotnet test --filter "TC6=U05"`. Verbose output: add `--logger "console;verbosity=detailed"`.

## Isolation notes
* Every read-back (`Db`) opens a new, non-pooled Npgsql connection - never the API's context.
* Seeding is raw SQL, so state does not depend on the domain classes under test.
* The test project reuses the shared `EquipmentBorrowing.Contracts` DTOs; a contract rename would not be caught by deserialization
  alone, so route/JSON-name checks are also asserted via raw bodies where it matters (added in later batches).
