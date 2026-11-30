# Campus Equipment Borrowing System - Architecture

## Laboratory Activity 6 - Verification

Lab 6 continues this repository and adds the PostgreSQL-backed xUnit test project at
`tests/EquipmentBorrowing.Tests`. Test setup, the disposable database connection setting, and
scenario filters are documented in [`tests/EquipmentBorrowing.Tests/README.md`](tests/EquipmentBorrowing.Tests/README.md).

From the solution folder, run the full suite with:

```powershell
dotnet test tests/EquipmentBorrowing.Tests/EquipmentBorrowing.Tests.csproj
```

The suite requires a disposable PostgreSQL database named with `lab6` or `test` in its name;
set `EQUIPMENTBORROWING_TEST_DB_CONNECTION` in the shell first. Never point it at production or
personal data. The test project creates its schema and resets its controlled fixtures.

Lab 6 execution results, case-to-test traceability, manual acceptance notes, and selected evidence
are in [`docs/lab6-execution-record.md`](docs/lab6-execution-record.md),
[`docs/lab6-traceability.md`](docs/lab6-traceability.md), and
[`docs/lab6-test-status.md`](docs/lab6-test-status.md).

---

## 1. Solution Structure
* **Domain:** Contains the core business rules and concepts (Student, Equipment, Borrowing). It does not depend on any other project.
* **Application:** Coordinates the operations/use cases (BorrowEquipmentService). It defines the repository interfaces but doesn't know how data is stored.
* **Infrastructure:** Contains the technical implementations for data access (InMemory repositories).
* **Console:** The executable project that wires the dependencies together and runs the demonstration.

## 2. Dependency Direction
Console / Future UI
          │
          ▼
     Application
       │      ▲
       ▼      │
     Domain   │
              │
     Infrastructure

## 3. Use Case Mapping
* **Actor:** Student
* **Use Case:** Borrow Equipment
* **Application Service:** BorrowEquipmentService
* **Domain Objects Used:** Student, Equipment, Borrowing, BorrowingStatus
* **Repository Interfaces Used:** IStudentRepository, IEquipmentRepository, IBorrowingRepository
* **Infrastructure Implementations Used:** InMemoryStudentRepository, InMemoryEquipmentRepository, InMemoryBorrowingRepository

## 4. Reflection
* **Why should the application service depend on a repository interface instead of directly depending on a database implementation?**
  It enforces the Separation of Concerns. The business logic stays independent of the data storage, meaning we can swap databases or test the code without rewriting our core rules.
* **Which parts of your current solution could remain unchanged if SQLite were added later?**
  The `EquipmentBorrowing.Domain` and `EquipmentBorrowing.Application` projects would remain completely untouched.
* **Which project would eventually contain Avalonia Views?**
  A new external Presentation/UI project, situated at the same level as the Console project.
* **Should an Avalonia button directly execute database queries? Why or why not?**
  No. The UI should only be responsible for displaying data and capturing input. Bypassing the Application layer to query the database directly skips all the business rule validations (like checking borrow limits).
* **What part of your implementation represents the actual business operation requested by the actor?**
  The `BorrowAsync` method inside the `BorrowEquipmentService`.

---

# Laboratory Activity 2 - Avalonia UI and MVVM

## 5. Desktop Project

`EquipmentBorrowing.Desktop` is the new presentation layer. It is responsible for displaying information,
collecting user input, holding presentation state, and invoking existing application operations - nothing
more. It references `EquipmentBorrowing.Application` (for the repository interfaces and the
`BorrowEquipmentService` / `ReturnEquipmentService` application services) and
`EquipmentBorrowing.Infrastructure` (so it can register the concrete in-memory repositories at startup). It
does **not** implement any borrowing rules; every rule that existed in `EquipmentBorrowing.Domain` and
`EquipmentBorrowing.Application` from Laboratory Activity 1 is unchanged and untouched by this project.

Two small additions were made to the existing layers to support the UI, both are additive and do not change
any existing rule:
* `IEquipmentRepository`, `IStudentRepository`, and `IBorrowingRepository` gained `GetAllAsync()` (and
  `IBorrowingRepository` also gained `GetByIdAsync` / `UpdateAsync`) so the UI can list data instead of
  looking up one record at a time.
* `BorrowEquipmentService.BorrowAsync` now returns a `BorrowResult` (success flag + specific failure reason +
  message) instead of a plain `bool`, and accepts the expected return date as a parameter instead of
  hard-coding 7 days. A new `ReturnEquipmentService` / `ReturnResult` pair was added for the Return Equipment
  use case, following the same pattern as `BorrowEquipmentService`.

## 6. Updated Architecture

```
Avalonia View (Views/*.axaml)
      │
      │  Binding / Command
      ▼
ViewModel (ViewModels/*.cs)
      │
      │  Application Operation
      ▼
Application Service (BorrowEquipmentService / ReturnEquipmentService)
      │
      ├──────────► Domain (Student, Equipment, Borrowing)
      │
      ▼
Repository Interface (IStudentRepository, IEquipmentRepository, IBorrowingRepository)
      ▲
      │
Infrastructure Implementation (InMemory* repositories)
```

`App.axaml.cs` is the composition root: it registers the in-memory repositories as singletons (so state is
shared across the whole app), the two application services, and the ViewModels with
`Microsoft.Extensions.DependencyInjection`, then resolves `MainWindowViewModel` for the main window.

## 7. Borrow Equipment Flow

1. The user selects a student and a piece of equipment in `EquipmentView`, picks an expected return date, and
   presses **Borrow Equipment**.
2. This invokes `EquipmentViewModel.BorrowCommand` (a `[RelayCommand]`-generated `AsyncRelayCommand`).
3. The command first runs **presentation validation only**: is a student selected, is equipment selected, is a
   date chosen, is the date not in the past. If any check fails, the ViewModel sets `StatusMessage` and stops -
   no application service is called.
4. If presentation validation passes, the ViewModel calls
   `BorrowEquipmentService.BorrowAsync(studentId, equipmentId, expectedReturnDate)`.
5. The service loads the `Student` and `Equipment` domain objects, evaluates the actual business rules
   (`student.CanBorrow()`, `equipment.IsAvailable`), and either creates a `Borrowing` and persists it through
   the repositories, or returns a `BorrowResult.Fail(...)` with a specific reason.
6. The ViewModel receives the `BorrowResult`, displays `result.Message` in `StatusMessage`, and - only on
   success - reloads the equipment list and raises `EquipmentBorrowed`, which `MainWindowViewModel` uses to
   refresh `BorrowingsViewModel` even if the user hasn't navigated there yet.

## 8. Return Equipment Flow

1. The user selects a row in `BorrowingsView` (binding `SelectedBorrowing`) and presses **Return Equipment**.
2. `BorrowingsViewModel.ReturnCommand` runs, first checking (presentation validation) that a borrowing is
   actually selected.
3. It then calls `ReturnEquipmentService.ReturnAsync(borrowingId)`.
4. The service locates the `Borrowing`, checks it hasn't already been returned, marks it returned, marks the
   related `Equipment` available again, decrements the student's active borrowing count, and persists the
   changes through the repositories - all business logic, none of it in the ViewModel.
5. The ViewModel shows `result.Message`, and on success reloads the borrowings list and raises
   `EquipmentReturned`, which `MainWindowViewModel` uses to refresh `EquipmentViewModel` automatically.

## 9. Architectural Reflection

**Why should the View not call a repository directly?**
The View only knows how to display things and raise input events. If it called a repository directly it would
bypass every business rule the Application/Domain layers enforce (borrow limits, availability checks) and
would tie the interface permanently to one storage mechanism.

**Why should business rules not be implemented in the ViewModel?**
The ViewModel's job is presentation state and coordinating calls to application services. Duplicating a rule
like "equipment must be available" in the ViewModel creates two places that can drift apart, and it means the
rule can't be reused or tested outside of the UI (e.g. from the Console project or unit tests).

**What is the responsibility of the ViewModel?**
Holding presentation state (selected items, status messages, observable collections), exposing commands the
View can bind to, doing input-level (presentation) validation, and calling into the appropriate application
service - then reporting whatever that service decides back to the View.

**Why can the existing Application layer work without knowing that Avalonia is being used?**
`BorrowEquipmentService` and `ReturnEquipmentService` depend only on the repository interfaces and Domain
types, both defined in projects that don't reference Avalonia. They have no idea whether they're being called
by a console app, a desktop UI, or a unit test - which is exactly why they didn't need to change to gain a
graphical front end.

**What advantage is gained from registering dependencies in one composition point?**
`App.axaml.cs` is the only place that knows the concrete implementation types (`InMemoryEquipmentRepository`,
etc.). Every other class - services and ViewModels - only depends on interfaces or other services through
their constructors. Swapping an implementation, or changing a lifetime, is a one-line change in one file
instead of a search-and-replace across the codebase.

**If the in-memory repository were replaced by SQLite later, which parts of the current interface should
remain largely unchanged?**
Everything above the Infrastructure layer: the Domain models, the repository interfaces, the application
services, and the entire Desktop project (Views and ViewModels). Only the `InMemory*Repository` classes would
be replaced with SQLite-backed implementations, and the one line in `App.axaml.cs` that registers them.
---
# Laboratory Activity 3 - From In-Memory Data to Persistent Storage

## 1. Relational Database Design

![Database diagram](docs/database-diagram.png)

| Table | Columns | Keys and constraints |
|---|---|---|
| **Students** | Id, Name, IsAllowedToBorrow, ActiveBorrowings | PK `Id`. `Name` required (max 100) and indexed. CHECK: `ActiveBorrowings` between 0 and 3. |
| **Equipment** | Id, Name, IsAvailable | PK `Id`. `Name` required (max 100) and **unique**. |
| **Borrowings** | Id, StudentId, EquipmentId, BorrowDate, ExpectedReturnDate, Status | PK `Id`. FK `StudentId` -> Students.Id and FK `EquipmentId` -> Equipment.Id, both `ON DELETE RESTRICT`. All columns required. `Status` stored as text (`Active` / `Returned`) and indexed. |

Relationships: one student has many borrowings, and one piece of equipment appears in many borrowings over time. Each borrowing belongs to exactly one student and one equipment item. A borrowing stores only the two foreign keys, not the student's or equipment's details, so nothing is duplicated.

The SQL demonstrations are in `docs/database-queries.sql`.

## 2. SQLite and EF Core

SQLite and Entity Framework Core were added only to the **Infrastructure** project (plus `Microsoft.EntityFrameworkCore.Design` in Desktop for the migration tool):

```
dotnet add src/EquipmentBorrowing.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite
dotnet add src/EquipmentBorrowing.Infrastructure package Microsoft.EntityFrameworkCore.Design
dotnet add src/EquipmentBorrowing.Desktop package Microsoft.EntityFrameworkCore.Design
```

The database file is `%LocalAppData%\EquipmentBorrowing\equipmentborrowing.db`. The path is built in one place (`DatabasePaths`) so the app and the migration tool use the same file. The Domain, Application and Views were not changed.

## 3. DbContext

`EquipmentBorrowingDbContext` is the EF Core gateway to the database. It exposes `Students`, `Equipment` and `Borrowings` as `DbSet`s, tracks changes to the entities loaded through it, translates LINQ into SQL, and writes the changes with `SaveChangesAsync`. Its `OnModelCreating` loads the three `IEntityTypeConfiguration` classes (`StudentConfiguration`, `EquipmentConfiguration`, `BorrowingConfiguration`), so the domain classes contain no persistence settings. Only the repositories use it; Views and ViewModels never touch it.

## 4. Repository Transition

Before (Lab 2):

```
Repository Interface -> InMemory Repository (lists in memory, lost on exit)
```

After (Lab 3):

```
Repository Interface -> EF Core Repository -> DbContext -> SQLite
```

The interfaces (`IStudentRepository`, `IEquipmentRepository`, `IBorrowingRepository`) did not change. `EfStudentRepository`, `EfEquipmentRepository` and `EfBorrowingRepository` implement them, and the only code change outside Infrastructure was the dependency-injection registration in `App.axaml.cs`. The in-memory classes were kept and are no longer registered by the desktop app.

The repositories share one scoped `DbContext`. This is why the student's `ActiveBorrowings` change in `BorrowEquipmentService` is saved together with the equipment and borrowing changes.

## 5. Migration Process

Create the migration and apply it (run from the solution folder):

```
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/EquipmentBorrowing.Infrastructure --startup-project src/EquipmentBorrowing.Desktop --output-dir Migrations
dotnet ef database update --project src/EquipmentBorrowing.Infrastructure --startup-project src/EquipmentBorrowing.Desktop
```

The generated files are in `src/EquipmentBorrowing.Infrastructure/Migrations`. The app also calls `Database.Migrate()` at startup through `DatabaseInitializer`, which applies pending migrations and then seeds the data (3 students, 7 equipment items, 4 active borrowings) **only if the tables are empty**. It never recreates or overwrites the database.

## 6. Generated SQL

The queries are in `BorrowingQueries.cs`. The SQL was captured with `ToQueryString()` (see `SqlInspector.cs`).

### Query 1 - Available equipment

LINQ:

```csharp
_context.Equipment
    .AsNoTracking()
    .Where(e => e.IsAvailable)
    .OrderBy(e => e.Name);
```

Generated SQL:

```sql
SELECT "e"."Id", "e"."IsAvailable", "e"."Name"
FROM "Equipment" AS "e"
WHERE "e"."IsAvailable"
ORDER BY "e"."Name"
```

Explanation: EF Core turns the `Where` into `WHERE "e"."IsAvailable"` (SQLite treats the 0/1 column as a boolean) and the `OrderBy` into `ORDER BY "e"."Name"`. The filtering and sorting happen inside SQLite, so only the matching rows are loaded.

### Query 2 - Active borrowings with student and equipment

LINQ:

```csharp
from b in _context.Borrowings.AsNoTracking()
join s in _context.Students on b.StudentId equals s.Id
join e in _context.Equipment on b.EquipmentId equals e.Id
where b.Status == BorrowingStatus.Active
orderby b.BorrowDate
select new ActiveBorrowingRow(b.Id, s.Name, e.Name, b.BorrowDate, b.ExpectedReturnDate);
```

Generated SQL:

```sql
SELECT "b"."Id", "s"."Name", "e"."Name", "b"."BorrowDate", "b"."ExpectedReturnDate"
FROM "Borrowings" AS "b"
INNER JOIN "Students" AS "s" ON "b"."StudentId" = "s"."Id"
INNER JOIN "Equipment" AS "e" ON "b"."EquipmentId" = "e"."Id"
WHERE "b"."Status" = 'Active'
ORDER BY "b"."BorrowDate"
```

Explanation: the two LINQ `join`s become SQL `INNER JOIN`s that follow the foreign keys. The enum comparison becomes a text comparison with `'Active'` because `Status` is stored as text, and the `select` fetches only the columns the screen needs.

### Query 3 - Active borrowings for a student

`ActiveBorrowingsForStudentQuery(studentId)` filters `Borrowings` by `StudentId` and `Status == Active`, and `CountActiveBorrowingsForStudentAsync` counts them with `CountAsync()`. It gives a count derived from the Borrowings table, which can be compared against the stored `Students.ActiveBorrowings` counter used by the 3-item limit rule.

Generated SQL:

```sql
.param set @studentId 3

SELECT "b"."Id", "b"."BorrowDate", "b"."EquipmentId", "b"."ExpectedReturnDate", "b"."Status", "b"."StudentId"
FROM "Borrowings" AS "b"
WHERE "b"."StudentId" = @studentId AND "b"."Status" = 'Active'
```

Explanation: the student id is sent as a SQL parameter (`@studentId`) instead of being pasted into the SQL text, which is how EF Core avoids SQL injection and lets SQLite reuse the query plan.

Using LINQ does not remove SQL concepts: the joins, filters, ordering and keys above are still what the database executes.

---

# Laboratory Activity 5 - API Integration and Acceptance Testing

This section describes the current Activity 5 architecture. Earlier activity notes are retained in this README as project history; the Activity 5 setup below is the current way to run the solution.

## 1. Team and continuity baseline

- Aidrian Wyn M. Brillo - 2023303534
- George Walter Mindoro - 2022304036
- Activity 4 baseline: commit `6e2d90d96f02566fbb06e38232c97f4f9f3ba8aa`, the `activity4-postgresql` branch head preserved in the user-supplied `Brillo&Mindoro_Act4_Submission.zip` archive.
- The baseline source snapshot and continuity limits are recorded in [`docs/lab5-baseline.md`](docs/lab5-baseline.md). No `lab4-submitted` tag was added because the archive contained no submission receipt to authenticate a separate submitted tag.
- The completed revision is tagged `lab5-submitted` in Git.

## 2. Current architecture

```text
Avalonia Views and ViewModels
          │ asynchronous JSON over HTTP
          ▼
EquipmentBorrowing.Api (/api/v1)
          │ application services and repository interfaces
          ▼
EquipmentBorrowing.Application + Domain
          │ EF Core repositories, transaction and row locks
          ▼
PostgreSQL

Desktop also references EquipmentBorrowing.Contracts for the shared JSON shapes.
Desktop does not reference Application, Infrastructure, EF Core, or PostgreSQL.
```

The API is independently runnable and owns validation, state changes, dates, and error mapping. Checkout operations acquire PostgreSQL row locks and run inside a single EF transaction. The Avalonia client uses asynchronous HTTP, refreshes after successful changes, shows API validation/server feedback, distinguishes an absent HTTP response from HTTP 500, and does not retry a mutation whose outcome may be unknown.

## 3. Local setup

Prerequisites: .NET 10 SDK and PostgreSQL. Keep the connection string in a process environment variable; never commit it.

1. Create a **disposable** database named `equipmentborrow_lab5` in local PostgreSQL.
2. In PowerShell, set the connection string and apply migrations from the repository root:

   ```powershell
   $env:EQUIPMENTBORROWING_DB_CONNECTION = "Host=localhost;Database=equipmentborrow_lab5;Username=postgres;Password=<your-local-password>"
   dotnet tool install --global dotnet-ef --version 10.0.12
   dotnet ef database update --project src/EquipmentBorrowing.Infrastructure --startup-project src/EquipmentBorrowing.Api
   ```

   If `dotnet-ef` 10 is already installed, skip the install command. The design-time context factory uses the same environment variable as the API.
3. Restore the test fixture in that disposable database. `docs/reset_lab5_dataset.sql` first checks that the active database name is exactly `equipmentborrow_lab5`, then resets it to the instructor's S1-S4 and E1-E7 data. It is destructive and must not be run against any other database.
4. Start the API in a PowerShell window:

   ```powershell
   $env:EQUIPMENTBORROWING_DB_CONNECTION = "Host=localhost;Database=equipmentborrow_lab5;Username=postgres;Password=<your-local-password>"
   $env:EQUIPMENTBORROWING_CLOCK_DATE = "2026-11-10"
   dotnet run --project src/EquipmentBorrowing.Api --urls http://localhost:5080
   ```

   `EQUIPMENTBORROWING_CLOCK_DATE` is optional; omit it to use the API host's local date. Set it to the documented fixture date when running the supplied dated cases.
5. In a second PowerShell window, start Avalonia:

   ```powershell
   $env:EQUIPMENTBORROWING_API_BASE_URL = "http://localhost:5080/"
   dotnet run --project src/EquipmentBorrowing.Desktop
   ```

   The desktop can point to another API URL using `EQUIPMENTBORROWING_API_BASE_URL`. Its default is `http://localhost:5080/`.

For an independent API-only check, use `GET http://localhost:5080/healthz` and `GET http://localhost:5080/openapi/v1.json`. The API contract is summarized in [`docs/api-contract.md`](docs/api-contract.md); the complete machine-readable contract is at [`src/EquipmentBorrowing.Api/openapi.json`](src/EquipmentBorrowing.Api/openapi.json).

## 4. Migrations and persistence notes

The original PostgreSQL migrations are preserved. `20261120150000_AddReturnedDate` adds a nullable date field so newly returned items retain the actual server-local return date. The Activity 4 schema did not record historical return dates, so old returned rows remain with `ReturnedDate = NULL`; the migration does not fabricate values. New returns save the date and retain the original borrowing row and relationships.

The API does not migrate or seed an arbitrary database at startup. Apply migrations explicitly, then use the guarded SQL fixture only in the named disposable database. For a new local schema, EF will run the preserved migrations in order.

## 5. Traceability and acceptance record

- The completed UC-01 through UC-16 implementation-reference matrix is in [`docs/lab5-traceability.md`](docs/lab5-traceability.md).
- One consolidated T01-T08 execution record is in [`docs/lab5-acceptance-record.md`](docs/lab5-acceptance-record.md). It distinguishes the successful solution build from acceptance results and marks every unexecuted acceptance case **Not run**.
- Run each T01-T08 case from the Activity 5 reference against the disposable database. Reset the fixture before each case, resolve IDs through the API, capture request and response bodies, and save fresh PostgreSQL reads for mutations and rollback. Never record a status as Pass from an HTTP response alone.

## 6. Completed revision

The Activity 5 source revision is marked by the Git tag `lab5-submitted`. Resolve its commit with `git rev-parse 'lab5-submitted^{commit}'`. The original Activity 4 commit history remains in the repository.

---

# Archived Earlier-Activity Notes

The following persistence demonstration and screenshots are carried over from earlier work. They document the prior SQLite workflow and are not Activity 5 PostgreSQL API acceptance evidence; see [`docs/lab5-acceptance-record.md`](docs/lab5-acceptance-record.md) for the Activity 5 execution status.

### Tracking and no-tracking queries

| Operation | Behavior | Why |
|---|---|---|
| Equipment list, borrowings list, students list (`GetAllAsync`) and all queries in `BorrowingQueries` | `AsNoTracking()` | The data is only displayed, so EF does not need to watch it. This uses less memory and is faster. |
| `GetByIdAsync` for equipment, student and borrowing | Tracked | The borrow and return services change `IsAvailable`, `ActiveBorrowings` and `Status` on these objects. EF must track them so `SaveChangesAsync` can generate the `UPDATE`. |

## 7. Persistence Demonstration

1. Started the app and borrowed the Oscilloscope as Alice ("Equipment borrowed successfully").
2. Closed the app completely and started it again. The Oscilloscope was still Borrowed.
3. Returned the Oscilloscope, closed the app, and started it again. It was Available.
4. Opened `equipmentborrowing.db` in DB Browser for SQLite. The `Borrowings` table holds the records with `Status` = `Returned`, and `Equipment.IsAvailable` is back to 1.

Failed scenarios were also checked: Carlo (already at the 3-item limit) is refused, and borrowing unavailable equipment is refused.

## 8. Architectural Reflection

1. **Why did the application not need to be completely rewritten?** The services and ViewModels depend on repository interfaces, not on how data is stored. Only the repository implementations and the DI registration changed.
2. **Why should the ViewModel not use DbContext directly?** It would tie the UI to EF Core and SQLite, mix persistence into presentation logic, bypass the business rules in the services, and make testing and replacing the database harder.
3. **What responsibility does the repository implementation now perform?** It translates the repository operations into EF Core queries and updates, and saves the changes through the `DbContext` to SQLite.
4. **What is the purpose of an EF Core migration?** It records the database schema in versioned code, so the same structure can be created or updated reproducibly from the project history instead of being built by hand.
5. **Why are foreign keys important in the borrowing database?** They guarantee every borrowing points to a real student and a real equipment item, and `ON DELETE RESTRICT` prevents deleting records that still have borrowing history.
6. **Why can a read-only query benefit from AsNoTracking()?** EF Core skips creating change-tracking snapshots for entities that will never be saved, which saves memory and time on display-only data.
7. **What would happen if SQLite were replaced by another provider?** Views, ViewModels, services and domain classes would stay the same. Only the provider package, the connection configuration in the DI setup, and the migrations would need to change.

## 9. Evidence Screenshots

| Evidence | Screenshot |
|---|---|
| Database tables (SQLite viewer) | ![tables](docs/screenshots/01-database-tables.png) |
| Stored Students | ![students](docs/screenshots/02a-students-data.png) |
| Stored Equipment | ![equipment](docs/screenshots/02b-equipment-data.png) |
| Stored Borrowings | ![borrowings](docs/screenshots/02c-borrowings-data.png) |
| Successful borrowing | ![borrow](docs/screenshots/03-borrow-success.png) |
| Refused borrowing (limit reached) | ![refused](docs/screenshots/04-borrow-refused-limit.png) |
| Borrowing still exists after restart | ![restart](docs/screenshots/05-persistence-after-restart.png) |
| Return preserved after restart | ![return](docs/screenshots/06-return-success-after-restart.png) |
| Migration files | ![migrations](docs/screenshots/07-migrations-folder.png) |
| Generated SQL | ![sql](docs/screenshots/08-generated-sql.png) |
| Successful `dotnet build` | ![build](docs/screenshots/09-build-succeeded.png) |

