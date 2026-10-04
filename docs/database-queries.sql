-- ITSD 81 Laboratory Activity 3 - Campus Equipment Borrowing System
-- Demonstration queries for the SQLite database (equipmentborrowing.db)

-- 1. Basic retrieval: all equipment
SELECT *
FROM Equipment;

-- 2. Filtering: only currently available equipment
SELECT Id, Name
FROM Equipment
WHERE IsAvailable = 1
ORDER BY Name;

-- 3. Join: active borrowings with student and equipment information
SELECT s.Name               AS Student,
       e.Name               AS Equipment,
       b.BorrowDate         AS Borrowed,
       b.ExpectedReturnDate AS Due
FROM Borrowings b
INNER JOIN Students  s ON s.Id = b.StudentId
INNER JOIN Equipment e ON e.Id = b.EquipmentId
WHERE b.Status = 'Active'
ORDER BY b.BorrowDate;

-- 4. Aggregate: number of active borrowings per student
SELECT s.Name AS Student,
       COUNT(b.Id) AS ActiveBorrowings
FROM Students s
LEFT JOIN Borrowings b
       ON b.StudentId = s.Id AND b.Status = 'Active'
GROUP BY s.Id, s.Name
ORDER BY ActiveBorrowings DESC;

-- 4b. Aggregate: number of equipment records by availability
SELECT CASE IsAvailable WHEN 1 THEN 'Available' ELSE 'Borrowed' END AS State,
       COUNT(*) AS Total
FROM Equipment
GROUP BY IsAvailable;

-- 5. Update: temporarily block a student from borrowing
UPDATE Students
SET IsAllowedToBorrow = 0
WHERE Name = 'Bob';

-- 5b. Restore the value so the demo data stays consistent
UPDATE Students
SET IsAllowedToBorrow = 1
WHERE Name = 'Bob';
