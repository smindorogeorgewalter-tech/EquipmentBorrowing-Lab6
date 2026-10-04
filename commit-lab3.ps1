# Creates separate, honestly-described commits from the changes you already made.
# Commits will carry today's date. Run from the solution folder.
if (-not (Test-Path ".git")) { Write-Host "Run this in the repository root (the folder containing .git)"; exit 1 }

if (-not (Test-Path ".gitignore")) {
@"
bin/
obj/
.vs/
*.user
"@ | Set-Content ".gitignore"
}

function Commit-Group($message, [string[]]$paths) {
    $existing = $paths | Where-Object { Test-Path $_ }
    if (-not $existing) { return }
    git add -- $existing 2>$null
    git diff --cached --quiet
    if ($LASTEXITCODE -ne 0) { git commit -m $message | Out-Null; Write-Host "Committed: $message" }
}

$infra = "src/EquipmentBorrowing.Infrastructure"
Commit-Group "Design relational database schema and add SQL demonstrations" @("docs/database-diagram.png","docs/database-queries.sql")
Commit-Group "Add SQLite and EF Core packages" @("$infra/EquipmentBorrowing.Infrastructure.csproj","src/EquipmentBorrowing.Desktop/EquipmentBorrowing.Desktop.csproj")
Commit-Group "Create application DbContext" @("$infra/Persistence/EquipmentBorrowingDbContext.cs","$infra/Persistence/DatabasePaths.cs","$infra/Persistence/EquipmentBorrowingDbContextFactory.cs")
Commit-Group "Configure entity relationships" @("$infra/Persistence/Configurations")
Commit-Group "Create initial database migration" @("$infra/Migrations")
Commit-Group "Add initial database seed data" @("$infra/Persistence/DatabaseInitializer.cs")
Commit-Group "Implement EF student, equipment and borrowing repositories" @("$infra/Repositories/EfStudentRepository.cs","$infra/Repositories/EfEquipmentRepository.cs","$infra/Repositories/EfBorrowingRepository.cs")
Commit-Group "Replace in-memory registrations and connect Avalonia app to SQLite" @("src/EquipmentBorrowing.Desktop/App.axaml.cs")
Commit-Group "Add LINQ database queries and inspect generated SQL" @("$infra/Repositories/BorrowingQueries.cs","$infra/Persistence/SqlInspector.cs")
Commit-Group "Update database documentation and add evidence screenshots" @("README.md","docs/screenshots")

git add -A
git diff --cached --quiet
if ($LASTEXITCODE -ne 0) { git commit -m "Refactor and finalize persistence layer" | Out-Null; Write-Host "Committed: Refactor and finalize persistence layer" }
git log --oneline -15
