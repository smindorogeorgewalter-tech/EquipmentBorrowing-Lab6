using System.Text.Json;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Api;

internal static class ApiEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapEquipmentBorrowingApi(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("/api/v1");
        MapEquipment(api);
        MapStudents(api);
        MapBorrowings(api);
        return routes;
    }

    private static void MapEquipment(RouteGroupBuilder api)
    {
        api.MapGet("/equipment", async (HttpRequest request, IEquipmentRepository repository) =>
        {
            if (!OnlyQueryKeys(request, "available", out var error)) return error!;
            bool? available = null;
            if (request.Query.TryGetValue("available", out var raw))
            {
                if (!bool.TryParse(raw, out var parsed))
                    return BadRequest("invalid_query", "The available query value must be true or false.");
                available = parsed;
            }

            var equipment = await repository.GetAllAsync();
            return Results.Ok(equipment
                .Where(item => available is null || item.IsAvailable == available)
                .Select(ToDto)
                .ToArray());
        });

        api.MapGet("/equipment/{id}", async (string id, IEquipmentRepository repository) =>
        {
            if (!TryId(id, out var parsedId, out var error)) return error!;
            var equipment = await repository.GetByIdAsync(parsedId);
            return equipment is null ? NotFound("equipment_not_found", "Equipment was not found.") : Results.Ok(ToDto(equipment));
        });

        api.MapPost("/equipment", async (
            HttpRequest request, IEquipmentRepository repository, CancellationToken cancellationToken) =>
        {
            var input = await ReadJsonAsync<EquipmentWriteRequest>(request,
                ["equipmentCode", "name", "description"], ["equipmentCode", "name"]);
            if (input.Error is not null) return input.ErrorResult();
            if (!ValidateEquipment(input.Value!, out var normalizedCode, out var message))
                return BadRequest("invalid_equipment", message!);

            if (await repository.ExistsByEquipmentIdentifierAsync(normalizedCode!))
                return Conflict("duplicate_equipment_code", "This equipment code is already registered.");

            var equipment = new Equipment
            {
                EquipmentIdentifier = normalizedCode!,
                Name = input.Value!.Name!.Trim(),
                Description = input.Value.Description
            };
            var created = await repository.AddAsync(equipment);
            return Results.Created($"/api/v1/equipment/{created.Id}", ToDto(created));
        });

        api.MapPut("/equipment/{id}", async (
            string id, HttpRequest request, IEquipmentRepository repository) =>
        {
            if (!TryId(id, out var parsedId, out var idError)) return idError!;
            var input = await ReadJsonAsync<EquipmentWriteRequest>(request,
                ["equipmentCode", "name", "description"], ["equipmentCode", "name", "description"]);
            if (input.Error is not null) return input.ErrorResult();
            if (!ValidateEquipment(input.Value!, out var normalizedCode, out var message))
                return BadRequest("invalid_equipment", message!);

            var equipment = await repository.GetByIdAsync(parsedId);
            if (equipment is null) return NotFound("equipment_not_found", "Equipment was not found.");
            if (await repository.ExistsByEquipmentIdentifierAsync(normalizedCode!, parsedId))
                return Conflict("duplicate_equipment_code", "This equipment code is already registered.");

            equipment.UpdateInformation(normalizedCode!, input.Value!.Name!.Trim(), input.Value.Description);
            await repository.UpdateAsync(equipment);
            return Results.Ok(ToDto(equipment));
        });

        api.MapGet("/equipment/{id}/borrowings", async (
            string id, IEquipmentRepository equipmentRepository, IBorrowingReadRepository borrowings) =>
        {
            if (!TryId(id, out var parsedId, out var error)) return error!;
            if (await equipmentRepository.GetByIdAsync(parsedId) is null)
                return NotFound("equipment_not_found", "Equipment was not found.");
            return Results.Ok((await borrowings.GetForEquipmentAsync(parsedId)).Select(ToDto).ToArray());
        });
    }

    private static void MapStudents(RouteGroupBuilder api)
    {
        api.MapGet("/students", async (HttpRequest request, IStudentRepository repository) =>
        {
            if (!OnlyQueryKeys(request, "search", out var error)) return error!;
            var search = request.Query.TryGetValue("search", out var raw) ? raw.ToString().Trim() : string.Empty;
            var students = await repository.GetAllAsync();
            return Results.Ok(students
                .Where(student => string.IsNullOrEmpty(search)
                    || student.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || student.StudentNumber.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Select(ToDto)
                .ToArray());
        });

        api.MapGet("/students/{id}", async (string id, IStudentRepository repository) =>
        {
            if (!TryId(id, out var parsedId, out var error)) return error!;
            var student = await repository.GetByIdAsync(parsedId);
            return student is null ? NotFound("student_not_found", "Student was not found.") : Results.Ok(ToDto(student));
        });

        api.MapPost("/students", async (HttpRequest request, IStudentRepository repository) =>
        {
            var input = await ReadJsonAsync<StudentWriteRequest>(request,
                ["studentNumber", "fullName", "contact"], ["studentNumber", "fullName"]);
            if (input.Error is not null) return input.ErrorResult();
            if (!ValidateStudent(input.Value!, out var normalizedNumber, out var message))
                return BadRequest("invalid_student", message!);
            if (await repository.ExistsByStudentNumberAsync(normalizedNumber!))
                return Conflict("duplicate_student_number", "This student number is already registered.");

            var created = await repository.AddAsync(new Student
            {
                StudentNumber = normalizedNumber!,
                Name = input.Value!.FullName!.Trim(),
                ContactInformation = input.Value.Contact
            });
            return Results.Created($"/api/v1/students/{created.Id}", ToDto(created));
        });

        api.MapPut("/students/{id}", async (string id, HttpRequest request, IStudentRepository repository) =>
        {
            if (!TryId(id, out var parsedId, out var idError)) return idError!;
            var input = await ReadJsonAsync<StudentWriteRequest>(request,
                ["studentNumber", "fullName", "contact"], ["studentNumber", "fullName", "contact"]);
            if (input.Error is not null) return input.ErrorResult();
            if (!ValidateStudent(input.Value!, out var normalizedNumber, out var message))
                return BadRequest("invalid_student", message!);

            var student = await repository.GetByIdAsync(parsedId);
            if (student is null) return NotFound("student_not_found", "Student was not found.");
            if (await repository.ExistsByStudentNumberAsync(normalizedNumber!, parsedId))
                return Conflict("duplicate_student_number", "This student number is already registered.");

            student.UpdateInformation(normalizedNumber!, input.Value!.FullName!.Trim(), input.Value.Contact);
            await repository.UpdateAsync(student);
            return Results.Ok(ToDto(student));
        });

        api.MapPatch("/students/{id}/eligibility", async (string id, HttpRequest request, IStudentRepository repository) =>
        {
            if (!TryId(id, out var parsedId, out var idError)) return idError!;
            var input = await ReadJsonAsync<StudentEligibilityRequest>(request, ["isEligible"], ["isEligible"]);
            if (input.Error is not null) return input.ErrorResult();
            if (input.Value!.IsEligible is null)
                return BadRequest("invalid_eligibility", "isEligible must be a boolean.");

            var student = await repository.GetByIdAsync(parsedId);
            if (student is null) return NotFound("student_not_found", "Student was not found.");
            if (student.IsAllowedToBorrow != input.Value.IsEligible.Value)
            {
                student.SetBorrowingEligibility(input.Value.IsEligible.Value);
                await repository.UpdateAsync(student);
            }
            return Results.Ok(ToDto(student));
        });

        api.MapGet("/students/{id}/borrowings", async (
            string id, IStudentRepository studentRepository, IBorrowingReadRepository borrowings) =>
        {
            if (!TryId(id, out var parsedId, out var error)) return error!;
            if (await studentRepository.GetByIdAsync(parsedId) is null)
                return NotFound("student_not_found", "Student was not found.");
            return Results.Ok((await borrowings.GetForStudentAsync(parsedId)).Select(ToDto).ToArray());
        });
    }

    private static void MapBorrowings(RouteGroupBuilder api)
    {
        api.MapGet("/borrowings", async (HttpRequest request, IBorrowingReadRepository repository) =>
        {
            if (!OnlyQueryKeys(request, "search", "status", "sort", "direction", out var error)) return error!;
            var statusText = request.Query.TryGetValue("status", out var rawStatus) ? rawStatus.ToString() : "All";
            BorrowingStatus? status = statusText.ToLowerInvariant() switch
            {
                "all" => null,
                "active" => BorrowingStatus.Active,
                "returned" => BorrowingStatus.Returned,
                _ => (BorrowingStatus?)null
            };
            if (status is null && !statusText.Equals("all", StringComparison.OrdinalIgnoreCase))
                return BadRequest("invalid_status", "status must be Active, Returned, or All.");

            var sort = request.Query.TryGetValue("sort", out var rawSort) ? rawSort.ToString() : "borrowedDate";
            if (sort is not ("borrowedDate" or "expectedReturnDate"))
                return BadRequest("invalid_sort", "sort must be borrowedDate or expectedReturnDate.");
            var direction = request.Query.TryGetValue("direction", out var rawDirection) ? rawDirection.ToString() : "asc";
            if (!direction.Equals("asc", StringComparison.OrdinalIgnoreCase)
                && !direction.Equals("desc", StringComparison.OrdinalIgnoreCase))
                return BadRequest("invalid_direction", "direction must be asc or desc.");

            var search = request.Query.TryGetValue("search", out var rawSearch) ? rawSearch.ToString() : null;
            var rows = await repository.SearchAsync(search, status, sort,
                direction.Equals("desc", StringComparison.OrdinalIgnoreCase));
            return Results.Ok(rows.Select(ToDto).ToArray());
        });

        api.MapGet("/borrowings/{id}", async (string id, IBorrowingReadRepository repository) =>
        {
            if (!TryId(id, out var parsedId, out var error)) return error!;
            var borrowing = await repository.GetByIdAsync(parsedId);
            return borrowing is null ? NotFound("borrowing_not_found", "Borrowing was not found.") : Results.Ok(ToDto(borrowing));
        });

        api.MapPost("/borrowings", async (
            HttpRequest request,
            EquipmentBorrowingDbContext db,
            BorrowingRowLocker rowLocker,
            BorrowEquipmentService service,
            TimeProvider clock,
            IBorrowingReadRepository details) =>
        {
            var input = await ReadJsonAsync<CreateBorrowingRequest>(request,
                ["studentId", "equipmentId", "expectedReturnDate"], ["studentId", "equipmentId", "expectedReturnDate"]);
            if (input.Error is not null) return input.ErrorResult();
            if (input.Value!.StudentId is null or <= 0 || input.Value.EquipmentId is null or <= 0)
                return BadRequest("invalid_reference", "studentId and equipmentId must be positive API IDs.");
            if (!ValidateDueDate(input.Value.ExpectedReturnDate, clock, out var dueDate, out var message))
                return BadRequest("invalid_return_date", message!);

            await using var transaction = await db.Database.BeginTransactionAsync();
            await rowLocker.LockStudentAsync(input.Value.StudentId.Value, request.HttpContext.RequestAborted);
            await rowLocker.LockEquipmentAsync(input.Value.EquipmentId.Value, request.HttpContext.RequestAborted);
            var result = await service.BorrowAsync(input.Value.StudentId.Value, input.Value.EquipmentId.Value,
                dueDate!.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified));
            if (!result.Success)
            {
                await transaction.RollbackAsync();
                return MapBorrowFailure(result);
            }

            await transaction.CommitAsync();
            var created = await details.GetByIdAsync(result.Borrowing!.Id);
            return Results.Created($"/api/v1/borrowings/{result.Borrowing.Id}", ToDto(created!));
        });

        api.MapPost("/checkout-requests", async (
            HttpRequest request,
            EquipmentBorrowingDbContext db,
            BorrowingRowLocker rowLocker,
            BorrowEquipmentService service,
            TimeProvider clock,
            IBorrowingReadRepository details) =>
        {
            var input = await ReadJsonAsync<CheckoutRequest>(request,
                ["studentId", "equipmentIds", "expectedReturnDate"], ["studentId", "equipmentIds", "expectedReturnDate"]);
            if (input.Error is not null) return input.ErrorResult();
            var ids = input.Value!.EquipmentIds;
            if (input.Value.StudentId is null or <= 0 || ids is null || ids.Count < 2
                || ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Count)
                return BadRequest("invalid_checkout", "Provide a positive studentId and at least two distinct positive equipmentIds.");
            if (!ValidateDueDate(input.Value.ExpectedReturnDate, clock, out var dueDate, out var message))
                return BadRequest("invalid_return_date", message!);

            await using var transaction = await db.Database.BeginTransactionAsync();
            await rowLocker.LockStudentAsync(input.Value.StudentId.Value, request.HttpContext.RequestAborted);
            foreach (var equipmentId in ids.Order())
                await rowLocker.LockEquipmentAsync(equipmentId, request.HttpContext.RequestAborted);

            var createdIds = new List<int>(ids.Count);
            foreach (var equipmentId in ids)
            {
                var result = await service.BorrowAsync(input.Value.StudentId.Value, equipmentId,
                    dueDate!.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified));
                if (!result.Success)
                {
                    await transaction.RollbackAsync();
                    return MapBorrowFailure(result);
                }
                createdIds.Add(result.Borrowing!.Id);
            }

            await transaction.CommitAsync();
            var rows = new List<BorrowingDto>(createdIds.Count);
            foreach (var id in createdIds)
                rows.Add(ToDto((await details.GetByIdAsync(id))!));
            return Results.Created("/api/v1/borrowings", new CheckoutResponse(rows));
        });

        api.MapPost("/borrowings/{id}/return", async (
            string id,
            HttpRequest request,
            EquipmentBorrowingDbContext db,
            BorrowingRowLocker rowLocker,
            IBorrowingRepository borrowingRepository,
            ReturnEquipmentService service,
            IBorrowingReadRepository details) =>
        {
            if (!TryId(id, out var parsedId, out var idError)) return idError!;
            var input = await ReadJsonAsync<ReturnBorrowingRequest>(request, [], []);
            if (input.Error is not null) return input.ErrorResult();

            var initial = await borrowingRepository.GetByIdAsync(parsedId);
            if (initial is null) return NotFound("borrowing_not_found", "Borrowing was not found.");
            await using var transaction = await db.Database.BeginTransactionAsync();
            await rowLocker.LockStudentAsync(initial.StudentId, request.HttpContext.RequestAborted);
            await rowLocker.LockEquipmentAsync(initial.EquipmentId, request.HttpContext.RequestAborted);
            await rowLocker.LockBorrowingAsync(parsedId, request.HttpContext.RequestAborted);
            await db.Entry(initial).ReloadAsync(request.HttpContext.RequestAborted);

            var result = await service.ReturnAsync(parsedId);
            if (!result.Success)
            {
                await transaction.RollbackAsync();
                return result.Reason switch
                {
                    ReturnFailureReason.BorrowingNotFound => NotFound("borrowing_not_found", result.Message),
                    ReturnFailureReason.AlreadyReturned => Conflict("already_returned", result.Message),
                    _ => NotFound("related_record_not_found", result.Message)
                };
            }

            await transaction.CommitAsync();
            return Results.Ok(ToDto((await details.GetByIdAsync(parsedId))!));
        });
    }

    private static bool ValidateStudent(StudentWriteRequest input, out string? normalizedNumber, out string? message)
    {
        normalizedNumber = null;
        message = null;
        if (string.IsNullOrWhiteSpace(input.StudentNumber))
        {
            message = "studentNumber is required.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(input.FullName))
        {
            message = "fullName is required.";
            return false;
        }
        normalizedNumber = Student.NormalizeIdentifier(input.StudentNumber);
        return true;
    }

    private static bool ValidateEquipment(EquipmentWriteRequest input, out string? normalizedCode, out string? message)
    {
        normalizedCode = null;
        message = null;
        if (string.IsNullOrWhiteSpace(input.EquipmentCode))
        {
            message = "equipmentCode is required.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            message = "name is required.";
            return false;
        }
        normalizedCode = Equipment.NormalizeIdentifier(input.EquipmentCode);
        return true;
    }

    private static bool ValidateDueDate(DateOnly? input, TimeProvider clock, out DateOnly? date, out string? message)
    {
        date = input;
        message = input is null ? "expectedReturnDate is required and must use YYYY-MM-DD." : null;
        if (input is null) return false;
        if (input.Value <= DateOnly.FromDateTime(clock.GetLocalNow().DateTime))
        {
            message = "expectedReturnDate must be later than the local checkout date.";
            return false;
        }
        return true;
    }

    private static IResult MapBorrowFailure(BorrowResult result) => result.Reason switch
    {
        BorrowFailureReason.StudentNotFound => NotFound("student_not_found", result.Message),
        BorrowFailureReason.EquipmentNotFound => NotFound("equipment_not_found", result.Message),
        BorrowFailureReason.StudentNotAllowedToBorrow => Conflict("student_not_eligible_or_limit_reached", result.Message),
        BorrowFailureReason.EquipmentUnavailable => Conflict("equipment_unavailable", result.Message),
        _ => Conflict("borrowing_rejected", result.Message)
    };

    private static BorrowingDto ToDto(BorrowingDetails borrowing) => new(
        borrowing.Id,
        borrowing.StudentId,
        borrowing.EquipmentId,
        DateOnly.FromDateTime(borrowing.BorrowedDate.ToLocalTime()),
        DateOnly.FromDateTime(borrowing.ExpectedReturnDate),
        borrowing.ReturnedDate is null ? null : DateOnly.FromDateTime(borrowing.ReturnedDate.Value),
        borrowing.Status.ToString(),
        borrowing.StudentNumber,
        borrowing.StudentName,
        borrowing.EquipmentCode,
        borrowing.EquipmentName);

    private static BorrowingDto ToDto(Borrowing borrowing) => new(
        borrowing.Id,
        borrowing.StudentId,
        borrowing.EquipmentId,
        DateOnly.FromDateTime(borrowing.BorrowDate.ToLocalTime()),
        DateOnly.FromDateTime(borrowing.ExpectedReturnDate),
        borrowing.ReturnedDate is null ? null : DateOnly.FromDateTime(borrowing.ReturnedDate.Value),
        borrowing.Status.ToString());

    private static StudentDto ToDto(Student student) => new(
        student.Id, student.StudentNumber, student.Name, student.ContactInformation, student.IsAllowedToBorrow);

    private static EquipmentDto ToDto(Equipment equipment) => new(
        equipment.Id, equipment.EquipmentIdentifier, equipment.Name, equipment.Description, equipment.IsAvailable);

    private static bool TryId(string raw, out int id, out IResult? error)
    {
        if (!int.TryParse(raw, out id) || id <= 0)
        {
            error = BadRequest("invalid_id", "The API ID must be a positive integer returned by this API.");
            return false;
        }
        error = null;
        return true;
    }

    private static bool OnlyQueryKeys(HttpRequest request, string key, out IResult? error) =>
        OnlyQueryKeys(request, [key], out error);

    private static bool OnlyQueryKeys(HttpRequest request, string key1, string key2, string key3, string key4, out IResult? error) =>
        OnlyQueryKeys(request, [key1, key2, key3, key4], out error);

    private static bool OnlyQueryKeys(HttpRequest request, IReadOnlyCollection<string> allowed, out IResult? error)
    {
        var unknown = request.Query.Keys.FirstOrDefault(key => !allowed.Contains(key, StringComparer.OrdinalIgnoreCase));
        if (unknown is not null)
        {
            error = BadRequest("invalid_query", $"Unsupported query parameter: {unknown}.");
            return false;
        }
        error = null;
        return true;
    }

    private static async Task<JsonReadResult<T>> ReadJsonAsync<T>(
        HttpRequest request, IReadOnlyCollection<string> allowed, IReadOnlyCollection<string> required)
    {
        if (request.ContentType is null || !request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
            return JsonReadResult<T>.Fail(new ApiError("invalid_content_type", "Content-Type must be application/json."));

        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body, cancellationToken: request.HttpContext.RequestAborted);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return JsonReadResult<T>.Fail(new ApiError("invalid_body", "The request body must be a JSON object."));

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!seen.Add(property.Name))
                    return JsonReadResult<T>.Fail(new ApiError("duplicate_field", $"Field {property.Name} appears more than once."));
                if (!allowed.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
                    return JsonReadResult<T>.Fail(new ApiError("unknown_field", $"Field {property.Name} is not accepted."));
            }
            var missing = required.FirstOrDefault(name => !seen.Contains(name));
            if (missing is not null)
                return JsonReadResult<T>.Fail(new ApiError("missing_field", $"Field {missing} is required."));

            var value = JsonSerializer.Deserialize<T>(document.RootElement.GetRawText(), JsonOptions);
            return value is null
                ? JsonReadResult<T>.Fail(new ApiError("invalid_body", "A request body is required."))
                : JsonReadResult<T>.Ok(value);
        }
        catch (JsonException)
        {
            return JsonReadResult<T>.Fail(new ApiError("invalid_json", "The request body must contain valid JSON with the documented field types."));
        }
    }

    private static IResult BadRequest(string code, string message) => Results.Json(new ApiError(code, message), statusCode: 400);
    private static IResult NotFound(string code, string message) => Results.Json(new ApiError(code, message), statusCode: 404);
    private static IResult Conflict(string code, string message) => Results.Json(new ApiError(code, message), statusCode: 409);

    private sealed record JsonReadResult<T>(T? Value, ApiError? Error)
    {
        public static JsonReadResult<T> Ok(T value) => new(value, null);
        public static JsonReadResult<T> Fail(ApiError error) => new(default, error);
        public IResult ErrorResult() => Results.Json(Error, statusCode: 400);
    }
}
