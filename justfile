set windows-shell := ["powershell.exe", "-NoLogo", "-NoProfile", "-Command"]

web     := "PetClinic.Web/PetClinic.Web.csproj"
infra   := "PetClinic.Infrastructure/PetClinic.Infrastructure.csproj"
tests   := "PetClinic.Tests/PetClinic.Tests.csproj"

# List available recipes
default:
    @just --list

# Build the solution
build:
    dotnet build

# Kill whatever is listening on the app port (macOS/Linux)
[unix]
kill:
    -lsof -ti :5139 | xargs kill -9 2>/dev/null

# Kill whatever is listening on the app port (Windows)
[windows]
kill:
    -Get-NetTCPConnection -LocalPort 5139 -State Listen -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force }

# Run the web app (kills any existing instance first)
run: kill
    dotnet run --project {{web}}

# Run with hot reload
watch:
    dotnet watch --project {{web}}

# Run the unit tests
test:
    dotnet test {{tests}}

# Clean build artifacts
clean:
    dotnet clean

# Add a new migration (usage: just migrate "MigrationName")
migrate name:
    dotnet ef migrations add {{name}} --project {{infra}} --startup-project {{web}}

# List applied migrations
migrations:
    dotnet ef migrations list --project {{infra}} --startup-project {{web}}

# Drop and recreate the database (destroys all data)
db-reset:
    dotnet ef database drop --force --project {{infra}} --startup-project {{web}}
    dotnet ef database update --project {{infra}} --startup-project {{web}}

# Remove the last migration
migrate-undo:
    dotnet ef migrations remove --project {{infra}} --startup-project {{web}}
