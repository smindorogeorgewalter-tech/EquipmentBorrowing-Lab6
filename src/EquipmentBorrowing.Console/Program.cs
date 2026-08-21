using System;
using System.Threading.Tasks;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Infrastructure.Repositories;

namespace EquipmentBorrowing.ConsoleApp;

class Program
{
    static async Task Main(string[] args)
    {
        // 1. Manual Dependency Injection
        var studentRepo = new InMemoryStudentRepository();
        var equipmentRepo = new InMemoryEquipmentRepository();
        var borrowingRepo = new InMemoryBorrowingRepository();

        var service = new BorrowEquipmentService(studentRepo, equipmentRepo, borrowingRepo);

        Console.WriteLine("--- Campus Equipment Borrowing System ---\n");

        // 2. Successful Case
        Console.WriteLine("[Scenario 1: Successful Borrowing]");
        bool success1 = await service.BorrowAsync(studentId: 1, equipmentId: 1);
        Console.WriteLine($"Student 1 borrowing Equipment 1 (Oscilloscope): {(success1 ? "APPROVED" : "DENIED")}\n");

        // 3. Failure Case - Equipment Unavailable (Because Student 1 just borrowed it)
        Console.WriteLine("[Scenario 2: Failure - Equipment Already Borrowed]");
        bool success2 = await service.BorrowAsync(studentId: 2, equipmentId: 1);
        Console.WriteLine($"Student 2 borrowing Equipment 1 (Oscilloscope): {(success2 ? "APPROVED" : "DENIED")}\n");

        // 4. Failure Case - Equipment Does Not Exist
        Console.WriteLine("[Scenario 3: Failure - Equipment Does Not Exist]");
        bool success3 = await service.BorrowAsync(studentId: 1, equipmentId: 99);
        Console.WriteLine($"Student 1 borrowing Equipment 99: {(success3 ? "APPROVED" : "DENIED")}\n");
    }
}