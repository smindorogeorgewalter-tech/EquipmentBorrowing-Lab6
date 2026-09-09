# Campus Equipment Borrowing System - Architecture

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