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

        var borrowService = new BorrowEquipmentService(studentRepo, equipmentRepo, borrowingRepo, TimeProvider.System);
        var returnService = new ReturnEquipmentService(borrowingRepo, equipmentRepo, studentRepo, TimeProvider.System);

        Console.WriteLine("--- Campus Equipment Borrowing System ---\n");

        // 2. Successful Case
        Console.WriteLine("[Scenario 1: Successful Borrowing]");
        var result1 = await borrowService.BorrowAsync(studentId: 1, equipmentId: 1, DateTime.UtcNow.AddDays(7));
        Console.WriteLine($"Student 1 borrowing Equipment 1 (Oscilloscope): {(result1.Success ? "APPROVED" : "DENIED")} - {result1.Message}\n");

        // 3. Failure Case - Equipment Unavailable (Because Student 1 just borrowed it)
        Console.WriteLine("[Scenario 2: Failure - Equipment Already Borrowed]");
        var result2 = await borrowService.BorrowAsync(studentId: 2, equipmentId: 1, DateTime.UtcNow.AddDays(7));
        Console.WriteLine($"Student 2 borrowing Equipment 1 (Oscilloscope): {(result2.Success ? "APPROVED" : "DENIED")} - {result2.Message}\n");

        // 4. Failure Case - Equipment Does Not Exist
        Console.WriteLine("[Scenario 3: Failure - Equipment Does Not Exist]");
        var result3 = await borrowService.BorrowAsync(studentId: 1, equipmentId: 99, DateTime.UtcNow.AddDays(7));
        Console.WriteLine($"Student 1 borrowing Equipment 99: {(result3.Success ? "APPROVED" : "DENIED")} - {result3.Message}\n");

        // 5. Return the equipment borrowed in Scenario 1
        Console.WriteLine("[Scenario 4: Successful Return]");
        if (result1.Borrowing is not null)
        {
            var returnResult = await returnService.ReturnAsync(result1.Borrowing.Id);
            Console.WriteLine($"Returning Borrowing #{result1.Borrowing.Id}: {(returnResult.Success ? "SUCCESS" : "FAILED")} - {returnResult.Message}\n");
        }
    }
}
