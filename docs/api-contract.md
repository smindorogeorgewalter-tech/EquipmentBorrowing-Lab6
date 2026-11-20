# Activity 5 API Contract

The API accepts and returns UTF-8 JSON under `/api/v1`. The complete machine-readable document is served at `/openapi/v1.json` and is also kept in [`src/EquipmentBorrowing.Api/openapi.json`](../src/EquipmentBorrowing.Api/openapi.json).

API IDs are opaque, stable record IDs returned by the API; student numbers and equipment codes are separate display identifiers. Dates are calendar dates in the API host's local time zone and use `YYYY-MM-DD`. Lists always return JSON arrays, including `[]` when no records match. New students start eligible, new equipment starts available, and availability, eligibility, status, IDs, borrow dates, and return dates are never editable through create/update bodies.

| API | Method and route | Purpose | Success | Main errors |
|---|---|---|---:|---|
| API-01 | `GET /api/v1/equipment?available=true` | List equipment; optional boolean filter | 200 | 400, 500 |
| API-02 | `GET /api/v1/students?search=...` | List students; partial name/number search | 200 | 400, 500 |
| API-03 | `GET /api/v1/students/{id}` | Read one student | 200 | 400, 404, 500 |
| API-04 | `POST /api/v1/students` | Register student | 201 + `Location` | 400, 409, 500 |
| API-05 | `PUT /api/v1/students/{id}` | Replace editable student fields | 200 | 400, 404, 409, 500 |
| API-06 | `PATCH /api/v1/students/{id}/eligibility` | Change eligibility; repeated value is a no-op | 200 | 400, 404, 500 |
| API-07 | `GET /api/v1/equipment/{id}` | Read one equipment record | 200 | 400, 404, 500 |
| API-08 | `POST /api/v1/equipment` | Register equipment | 201 + `Location` | 400, 409, 500 |
| API-09 | `PUT /api/v1/equipment/{id}` | Replace editable equipment fields | 200 | 400, 404, 409, 500 |
| API-10 | `POST /api/v1/borrowings` | Borrow one item | 201 + `Location` | 400, 404, 409, 500 |
| API-11 | `POST /api/v1/checkout-requests` | Borrow multiple items atomically | 201 | 400, 404, 409, 500 |
| API-12 | `POST /api/v1/borrowings/{id}/return` | Return an active borrowing (`{}` body) | 200 | 400, 404, 409, 500 |
| API-13 | `GET /api/v1/borrowings/{id}` | Read a borrowing | 200 | 400, 404, 500 |
| API-14 | `GET /api/v1/borrowings` | Search, filter, and sort history | 200 | 400, 500 |
| API-15 | `GET /api/v1/students/{id}/borrowings` | Read all borrowing history for a student | 200 | 400, 404, 500 |
| API-16 | `GET /api/v1/equipment/{id}/borrowings` | Read all borrowing history for equipment | 200 | 400, 404, 500 |

For API-14, `status` is `Active`, `Returned`, or `All` (default `All`); `sort` is `borrowedDate` or `expectedReturnDate` (default `borrowedDate`); `direction` is `asc` or `desc` (default `asc`). Search is trimmed and case-insensitive across student name, student number, and equipment name. A borrowing ID breaks date ties. Unsupported values return 400.

Errors use `{ "code": "...", "message": "..." }`. Invalid JSON, query syntax, missing required fields, or protected fields return 400; missing IDs return 404; duplicate identifiers and business-rule conflicts return 409; unexpected server/database errors return a safe 500. Wrong methods return 405 and unknown routes return 404. An unreachable API produces no HTTP status.

`expectedReturnDate` must be after the server-local checkout date. The server supplies borrowed/returned dates. The API rechecks eligibility, the three-active-item limit, and availability while holding PostgreSQL row locks. Multi-item checkout locks resources in stable order and commits every item together. Known failures roll back the transaction. A lost commit acknowledgement has an unknown outcome; the client refreshes before a user retries.
