using EquipmentBorrowing.Domain;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static void Initialize(EquipmentBorrowingDbContext context)
    {
        context.Database.Migrate();

        if (context.Students.Any() || context.Equipment.Any())
            return;

        var alice = new Student { Id = 1, Name = "Alice" };
        var bob = new Student { Id = 2, Name = "Bob" };
        var carlo = new Student { Id = 3, Name = "Carlo" };

        var oscilloscope = new Equipment { Id = 1, Name = "Oscilloscope" };
        var multimeter = new Equipment { Id = 2, Name = "Multimeter" };
        var laptop1 = new Equipment { Id = 3, Name = "Laptop 01" };
        var laptop2 = new Equipment { Id = 4, Name = "Laptop 02" };
        var projector = new Equipment { Id = 5, Name = "Projector" };
        var solderingStation = new Equipment { Id = 6, Name = "Soldering Station" };
        var arduinoKit = new Equipment { Id = 7, Name = "Arduino Kit" };

        context.Students.AddRange(alice, bob, carlo);
        context.Equipment.AddRange(oscilloscope, multimeter, laptop1, laptop2,
                                   projector, solderingStation, arduinoKit);

        // Bob has 1 active borrowing (Projector is unavailable).
        Lend(bob, projector, daysAgo: 2);

        // Carlo is at the 3-item limit, so borrowing a 4th will fail.
        Lend(carlo, laptop1, daysAgo: 3);
        Lend(carlo, laptop2, daysAgo: 3);
        Lend(carlo, solderingStation, daysAgo: 1);

        context.SaveChanges();

        void Lend(Student student, Equipment equipment, int daysAgo)
        {
            var now = DateTime.UtcNow;
            equipment.MarkAsBorrowed();
            student.RecordBorrowing();
            context.Borrowings.Add(new Borrowing(
                student.Id, equipment.Id, now.AddDays(-daysAgo), now.AddDays(7 - daysAgo)));
        }
    }
}