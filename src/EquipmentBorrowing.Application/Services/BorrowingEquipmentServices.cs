using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Services;

public class BorrowEquipmentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IBorrowingRepository _borrowingRepository;

    // Part F: Receive dependencies through the constructor
    public BorrowEquipmentService(
        IStudentRepository studentRepository,
        IEquipmentRepository equipmentRepository,
        IBorrowingRepository borrowingRepository)
    {
        _studentRepository = studentRepository;
        _equipmentRepository = equipmentRepository;
        _borrowingRepository = borrowingRepository;
    }

    public async Task<bool> BorrowAsync(int studentId, int equipmentId)
    {
        // 1. Retrieve data
        var student = await _studentRepository.GetByIdAsync(studentId);
        var equipment = await _equipmentRepository.GetByIdAsync(equipmentId);

        // 2. Validate existence and rules
        if (student == null || equipment == null) return false;
        if (!student.CanBorrow() || !equipment.IsAvailable) return false;

        // 3. Update domain states
        equipment.MarkAsBorrowed();
        student.RecordBorrowing();

        // 4. Create borrowing record (7 days duration)
        var borrowing = new Borrowing(
            student.Id, 
            equipment.Id, 
            DateTime.UtcNow, 
            DateTime.UtcNow.AddDays(7));

        // 5. Save changes via repositories
        await _equipmentRepository.UpdateAsync(equipment);
        await _borrowingRepository.AddAsync(borrowing);

        return true;
    }
}