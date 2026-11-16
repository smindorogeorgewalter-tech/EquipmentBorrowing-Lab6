SELECT "Id", "StudentNumber", "Name", "ContactInformation"
FROM "Students"
ORDER BY "Id";

SELECT "Id", "EquipmentIdentifier", "Name", "Description", "IsAvailable"
FROM "Equipment"
ORDER BY "Id";

SELECT
    b."Id",
    s."StudentNumber",
    e."EquipmentIdentifier",
    b."Status"
FROM "Borrowings" b
JOIN "Students" s ON s."Id" = b."StudentId"
JOIN "Equipment" e ON e."Id" = b."EquipmentId"
ORDER BY b."Id";
