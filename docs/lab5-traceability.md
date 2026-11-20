# Activity 5 Use-Case Traceability

The Lab 4 use-case suite remains the functional source. These references point to the API routes and implementation methods added for Activity 5. The evidence column points to the consolidated run record; cases not executed are explicitly marked Not run there.

| Lab 4 use case | Rules | Lab 5 API | Test | Implementation reference | Evidence reference |
|---|---|---|---|---|---|
| UC-01 | BR-05-07, 10, 18-19 | API-01 | T01, T07 | `ApiEndpoints.MapEquipment` (`GET /equipment`); `EquipmentViewModel.LoadAsync` | [T01](lab5-acceptance-record.md#t01), [T07](lab5-acceptance-record.md#t07) |
| UC-02 | BR-10, 18-19 | API-01 | T01, T07 | `ApiEndpoints.MapEquipment`; `EquipmentViewModel.LoadAsync` | [T01](lab5-acceptance-record.md#t01), [T07](lab5-acceptance-record.md#t07) |
| UC-03 | BR-08-11, 14-16, 18-19 | API-10, 13 | T04, T07 | `ApiEndpoints.MapBorrowings`; `BorrowEquipmentService.BorrowAsync`; `EquipmentViewModel.BorrowAsync` | [T04](lab5-acceptance-record.md#t04), [T07](lab5-acceptance-record.md#t07) |
| UC-04 | BR-14, 18-19 | API-14 | T01, T06, T07 | `ApiEndpoints` borrowing list; `BorrowingQueries.SearchAsync`; `BorrowingsViewModel.LoadAsync` | [T01](lab5-acceptance-record.md#t01), [T06](lab5-acceptance-record.md#t06), [T07](lab5-acceptance-record.md#t07) |
| UC-05 | BR-10, 13-16, 18-19 | API-12, 13 | T04, T07 | `ApiEndpoints` return route; `ReturnEquipmentService.ReturnAsync`; `BorrowingsViewModel.ReturnAsync` | [T04](lab5-acceptance-record.md#t04), [T07](lab5-acceptance-record.md#t07) |
| UC-06 | BR-08-12, 14-16, 18-19 | API-11 | T05, T07 | `ApiEndpoints` checkout request; `BorrowingRowLocker`; `BorrowEquipmentService.BorrowAsync` | [T05](lab5-acceptance-record.md#t05), [T07](lab5-acceptance-record.md#t07) |
| UC-07 | BR-14, 18-19 | API-02, 03, 15 | T01, T06, T07 | `ApiEndpoints.MapStudents`; `IBorrowingReadRepository.GetForStudentAsync` | [T01](lab5-acceptance-record.md#t01), [T06](lab5-acceptance-record.md#t06), [T07](lab5-acceptance-record.md#t07) |
| UC-08 | BR-14, 18-19 | API-01, 07, 16 | T01, T06, T07 | `ApiEndpoints.MapEquipment`; `IBorrowingReadRepository.GetForEquipmentAsync` | [T01](lab5-acceptance-record.md#t01), [T06](lab5-acceptance-record.md#t06), [T07](lab5-acceptance-record.md#t07) |
| UC-09 | BR-17-19 | API-14 | T06, T07 | `BorrowingQueries.SearchAsync`; `BorrowingsViewModel` filters | [T06](lab5-acceptance-record.md#t06), [T07](lab5-acceptance-record.md#t07) |
| UC-12 | BR-01-02, 16, 18-19 | API-04 | T02, T07 | `ApiEndpoints.MapStudents` create; `EfStudentRepository.AddAsync`; `StudentsViewModel.RegisterAsync` | [T02](lab5-acceptance-record.md#t02), [T07](lab5-acceptance-record.md#t07) |
| UC-13 | BR-01-03, 14, 16, 18-19 | API-02, 03, 05 | T02, T07 | `ApiEndpoints.MapStudents`; `EfStudentRepository.UpdateAsync`; `StudentsViewModel.RegisterAsync` | [T02](lab5-acceptance-record.md#t02), [T07](lab5-acceptance-record.md#t07) |
| UC-14 | BR-04, 08, 13-14, 18-19 | API-02, 03, 06 | T02, T07 | `ApiEndpoints` eligibility patch; `Student.SetBorrowingEligibility`; `StudentsViewModel.ToggleEligibilityAsync` | [T02](lab5-acceptance-record.md#t02), [T07](lab5-acceptance-record.md#t07) |
| UC-15 | BR-05-06, 10, 16, 18-19 | API-08 | T03, T07 | `ApiEndpoints.MapEquipment` create; `EfEquipmentRepository.AddAsync`; `EquipmentViewModel.SaveEquipmentAsync` | [T03](lab5-acceptance-record.md#t03), [T07](lab5-acceptance-record.md#t07) |
| UC-16 | BR-05-07, 10, 14, 16, 18-19 | API-01, 07, 09 | T03, T07 | `ApiEndpoints.MapEquipment`; `EfEquipmentRepository.UpdateAsync`; `EquipmentViewModel.SaveEquipmentAsync` | [T03](lab5-acceptance-record.md#t03), [T07](lab5-acceptance-record.md#t07) |
