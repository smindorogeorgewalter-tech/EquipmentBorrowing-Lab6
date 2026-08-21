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