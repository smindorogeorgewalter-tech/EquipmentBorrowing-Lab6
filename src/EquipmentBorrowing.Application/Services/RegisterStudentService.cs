
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Services;

public enum RegisterStudentFailureReason
{
    None,
    InvalidStudentNumber,
    InvalidName,
    DuplicateStudentNumber,
    RegistrationFailed
}

public class RegisterStudentResult
{
    public bool Success { get; init; }
    public RegisterStudentFailureReason Reason { get; init; }
    public string Message { get; init; } = string.Empty;
    public Student? Student { get; init; }

    public static RegisterStudentResult Ok(Student student) => new()
    {
        Success = true,
        Student = student,
        Message = "Student registered successfully."
    };

    public static RegisterStudentResult Fail(
        RegisterStudentFailureReason reason,
        string message) => new()
        {
            Success = false,
            Reason = reason,
            Message = message
        };
}

public class RegisterStudentService
{
    private readonly IStudentRepository _studentRepository;

    public RegisterStudentService(IStudentRepository studentRepository)
    {
        _studentRepository = studentRepository;
    }

    public async Task<RegisterStudentResult> RegisterAsync(
        string studentNumber,
        string name,
        string? contactInformation)
    {
        // Normalize and validate required fields.
        if (string.IsNullOrWhiteSpace(studentNumber))
        {
            return RegisterStudentResult.Fail(
                RegisterStudentFailureReason.InvalidStudentNumber,
                "Student number is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return RegisterStudentResult.Fail(
                RegisterStudentFailureReason.InvalidName,
                "Student name is required.");
        }

        var normalizedNumber = Student.NormalizeIdentifier(studentNumber);

        // Check for duplicate student numbers.
        if (await _studentRepository.ExistsByStudentNumberAsync(normalizedNumber))
        {
            return RegisterStudentResult.Fail(
                RegisterStudentFailureReason.DuplicateStudentNumber,
                "This student number is already registered.");
        }

        try
        {
            var student = new Student
            {
                StudentNumber = normalizedNumber,
                Name = name,
                ContactInformation = contactInformation
            };

            var registeredStudent =
                await _studentRepository.AddAsync(student);

            return RegisterStudentResult.Ok(registeredStudent);
        }
        catch (Exception)
        {
            return RegisterStudentResult.Fail(
                RegisterStudentFailureReason.RegistrationFailed,
                "Student registration failed. Please refresh the student list and try again.");
        }
    }
}
