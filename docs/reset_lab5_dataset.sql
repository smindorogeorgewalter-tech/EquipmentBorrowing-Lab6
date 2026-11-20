-- Destructive fixture reset. Run only against the disposable equipmentborrow_lab5 database.
DO $$
BEGIN
    IF current_database() <> 'equipmentborrow_lab5' THEN
        RAISE EXCEPTION 'Refusing to reset database %. Connect to equipmentborrow_lab5 only.', current_database();
    END IF;
END $$;

TRUNCATE TABLE "Borrowings", "Equipment", "Students" RESTART IDENTITY CASCADE;

INSERT INTO "Students"
    ("StudentNumber", "Name", "ContactInformation", "IsAllowedToBorrow", "ActiveBorrowings")
VALUES
    ('ST-100', 'Ada Cruz', NULL, TRUE, 1),
    ('ST-200', 'Ben Diaz', NULL, FALSE, 0),
    ('ST-300', 'Cara Lim', NULL, TRUE, 2),
    ('ST-400', 'Dani Ong', NULL, TRUE, 0);

INSERT INTO "Equipment"
    ("EquipmentIdentifier", "Name", "Description", "IsAvailable")
VALUES
    ('EQ-001', 'Camera', NULL, FALSE),
    ('EQ-002', 'Laptop', NULL, TRUE),
    ('EQ-003', 'Projector', NULL, TRUE),
    ('EQ-004', 'Tablet', NULL, FALSE),
    ('EQ-005', 'Microphone', NULL, FALSE),
    ('EQ-006', 'Tripod', NULL, TRUE),
    ('EQ-007', 'Speaker', NULL, TRUE);

INSERT INTO "Borrowings"
    ("StudentId", "EquipmentId", "BorrowDate", "ExpectedReturnDate", "ReturnedDate", "Status")
SELECT s."Id", e."Id", '2026-11-01 10:00:00+08'::timestamptz, DATE '2026-11-09', NULL, 'Active'
FROM "Students" s CROSS JOIN "Equipment" e
WHERE s."StudentNumber" = 'ST-100' AND e."EquipmentIdentifier" = 'EQ-001';

INSERT INTO "Borrowings"
    ("StudentId", "EquipmentId", "BorrowDate", "ExpectedReturnDate", "ReturnedDate", "Status")
SELECT s."Id", e."Id", '2026-11-02 10:00:00+08'::timestamptz, DATE '2026-11-12', DATE '2026-11-08', 'Returned'
FROM "Students" s CROSS JOIN "Equipment" e
WHERE s."StudentNumber" = 'ST-100' AND e."EquipmentIdentifier" = 'EQ-003';

INSERT INTO "Borrowings"
    ("StudentId", "EquipmentId", "BorrowDate", "ExpectedReturnDate", "ReturnedDate", "Status")
SELECT s."Id", e."Id", '2026-11-03 10:00:00+08'::timestamptz, DATE '2026-11-12', NULL, 'Active'
FROM "Students" s CROSS JOIN "Equipment" e
WHERE s."StudentNumber" = 'ST-300' AND e."EquipmentIdentifier" IN ('EQ-004', 'EQ-005');

-- Reset identity sequences after TRUNCATE and fixture insertion (IDs are still resolved through the API).
SELECT setval(pg_get_serial_sequence('"Students"', 'Id'), COALESCE(MAX("Id"), 1), MAX("Id") IS NOT NULL) FROM "Students";
SELECT setval(pg_get_serial_sequence('"Equipment"', 'Id'), COALESCE(MAX("Id"), 1), MAX("Id") IS NOT NULL) FROM "Equipment";
SELECT setval(pg_get_serial_sequence('"Borrowings"', 'Id'), COALESCE(MAX("Id"), 1), MAX("Id") IS NOT NULL) FROM "Borrowings";
