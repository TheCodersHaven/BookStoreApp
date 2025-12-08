# Initialize BookStore POS Local Database
# This script creates the SQLite database with the required schema

param(
    [string]$DatabasePath = "./local.db"
)

Write-Host "BookStore POS System - Database Initialization" -ForegroundColor Cyan
Write-Host "================================================" -ForegroundColor Cyan

# Check if database already exists
if (Test-Path $DatabasePath) {
    Write-Host "Database already exists at: $DatabasePath" -ForegroundColor Yellow
    $response = Read-Host "Do you want to recreate it? (y/n)"
    if ($response -ne "y") {
        Write-Host "Initialization cancelled." -ForegroundColor Yellow
        exit 0
    }
    Remove-Item $DatabasePath -Force
    Write-Host "Deleted existing database." -ForegroundColor Green
}

# Create new database
Write-Host "Creating new SQLite database..." -ForegroundColor Cyan

try {
    # Add SQLite assembly
    [Reflection.Assembly]::LoadFrom("./bin/System.Data.SQLite.dll") | Out-Null
} catch {
    Write-Host "Note: SQLite DLL not found in bin directory. Using default system SQLite." -ForegroundColor Yellow
}

# Read and execute schema
$schemaFile = "./config/database-schema.sql"

if (-not (Test-Path $schemaFile)) {
    Write-Host "ERROR: database-schema.sql not found at $schemaFile" -ForegroundColor Red
    exit 1
}

Write-Host "Reading schema from: $schemaFile" -ForegroundColor Green

$schema = Get-Content -Path $schemaFile -Raw

# Create connection and execute schema
$connectionString = "Data Source=$DatabasePath;Version=3;"
$connection = New-Object System.Data.SQLite.SQLiteConnection($connectionString)

try {
    $connection.Open()
    Write-Host "Database connection established." -ForegroundColor Green
    
    $command = $connection.CreateCommand()
    $command.CommandText = $schema
    $command.ExecuteNonQuery() | Out-Null
    
    Write-Host "Schema created successfully." -ForegroundColor Green
    
    $connection.Close()
    Write-Host "Database initialization completed successfully!" -ForegroundColor Green
    Write-Host "Database created at: $(Resolve-Path $DatabasePath)" -ForegroundColor Green
    Write-Host ""
    Write-Host "Default Admin Credentials:" -ForegroundColor Cyan
    Write-Host "Username: admin" -ForegroundColor Yellow
    Write-Host "Password: Admin@123" -ForegroundColor Yellow
    Write-Host "⚠️  Change these credentials on first login!" -ForegroundColor Red
} catch {
    Write-Host "ERROR: Failed to initialize database" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
