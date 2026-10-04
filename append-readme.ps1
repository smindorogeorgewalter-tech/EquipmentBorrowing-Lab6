# Appends the Lab 3 section to the end of README.md (creates README.md if missing).
$section = Get-Content -Raw -Encoding UTF8 ".\README-Lab3-section.md"
Add-Content -Path ".\README.md" -Value ("`r`n" + $section) -Encoding UTF8
Write-Host "Lab 3 section appended to README.md"
