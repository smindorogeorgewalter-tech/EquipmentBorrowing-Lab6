
using EquipmentBorrowing.Domain;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static void Initialize(EquipmentBorrowingDbContext context)
    {
        context.Database.Migrate();

        if (context.Students.Any() ||
            context.Equipment.Any() ||
            context.Borrowings.Any())
        {
            return;
        }

        using var transaction = context.Database.BeginTransaction();

        try
        {
            var alice = new Student
            {
                StudentNumber = "STU-001",
                Name = "Alice"
            };

            var bob = new Student
            {
                StudentNumber = "STU-002",
                Name = "Bob"
            };

            var carlo = new Student
            {
                StudentNumber = "STU-003",
                Name = "Carlo"
            };

            var oscilloscope = new Equipment
            {
                EquipmentIdentifier = "EQ-001",
                Name = "Oscilloscope"
            };

            var multimeter = new Equipment
            {
                EquipmentIdentifier = "EQ-002",
                Name = "Multimeter"
            };

            var laptop1 = new Equipment
            {
                EquipmentIdentifier = "EQ-003",
                Name = "Laptop 01"
            };

            var laptop2 = new Equipment
            {
                EquipmentIdentifier = "EQ-004",
                Name = "Laptop 02"
            };

            var projector = new Equipment
            {
                EquipmentIdentifier = "EQ-005",
                Name = "Projector"
            };

            var solderingStation = new Equipment
            {
                EquipmentIdentifier = "EQ-006",
                Name = "Soldering Station"
            };

            var arduinoKit = new Equipment
            {
                EquipmentIdentifier = "EQ-007",
                Name = "Arduino Kit"
            };

            context.Students.AddRange(alice, bob, carlo);

            context.Equipment.AddRange(
                oscilloscope,
                multimeter,
                laptop1,
                laptop2,
                projector,
                solderingStation,
                arduinoKit);

            context.SaveChanges();

            // Bob has one active borrowing.
            Lend(bob, projector, daysAgo: 2);

            // Carlo has three active borrowings.
            Lend(carlo, laptop1, daysAgo: 3);
            Lend(carlo, laptop2, daysAgo: 3);
            Lend(carlo, solderingStation, daysAgo: 1);

            context.SaveChanges();

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        void Lend(Student student, Equipment equipment, int daysAgo)
        {
            var now = DateTime.UtcNow;

            equipment.MarkAsBorrowed();
            student.RecordBorrowing();

            var expectedReturnDate = DateTime.SpecifyKind(
                now.AddDays(7 - daysAgo).Date,
                DateTimeKind.Unspecified);

            context.Borrowings.Add(new Borrowing(
                student.Id,
                equipment.Id,
                now.AddDays(-daysAgo),
                expectedReturnDate));
        }
    }
}
