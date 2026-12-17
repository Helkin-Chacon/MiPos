# MiPos - Database Migrations

This guide explains how to apply Entity Framework Core migrations to the
local PostgreSQL database, and how to repeat the process when the backend
developer adds new migrations.

It is a local development guide. It does not replace the backend deployment
process or the migration review done by the backend developer.

## 1. Key idea

Migrations live in:

```text
src/MiPos.Infrastructure/Persistence/Migrations/
```

Do **not** execute the migration `.cs` files manually. EF Core applies them
through the `dotnet ef` tool (or the Visual Studio Package Manager Console).

A single command applies every pending migration in order:

```powershell
dotnet ef database update --project src/MiPos.Infrastructure --startup-project src/MiPos.Api
```

EF Core records each applied migration in the `__EFMigrationsHistory` table.
If there are no pending migrations, the command does nothing.

`database update` only **applies** existing migrations. It does **not** create
a new migration when the model changes. If the model changed without a
migration, the backend developer must add it first.

## 2. Prerequisites

- .NET SDK 10 installed.
- `dotnet-ef` 10.x installed:

  ```powershell
  dotnet tool list --global
  ```

  If it is missing:

  ```powershell
  dotnet tool install --global dotnet-ef
  ```

- PostgreSQL running locally. In this environment the service is
  `postgresql-x64-19` and the binaries are under:

  ```text
  C:\Program Files\PostgreSQL\19\bin\
  ```

- The connection string `ConnectionStrings:DefaultConnection` stored in
  user secrets. Do not put credentials in `appsettings*.json` or in Git.

  The API project has a `UserSecretsId`, so the value is loaded when the
  environment is `Development`.

- `ASPNETCORE_ENVIRONMENT=Development` set in the terminal before running
  EF commands. This is what makes the user secrets available.

- The API stopped while applying migrations. `dotnet ef` builds the project,
  and the build can fail if the running API is holding the output DLLs.

## 3. Current pending migration

At the time of writing, the local database was last at:

```text
20261129025349_RemoveBusinessAndBranchCodes
```

The pending migration is:

```text
20261210222934_AddBusinessSuperAdmin
```

`AddBusinessSuperAdmin` is a **data-only** migration. It does not create
tables or columns. It:

- creates the `SUPERADMIN` role for each business;
- grants all permissions to `ADMINISTRATOR` and `SUPERADMIN`;
- promotes the first active administrator of each business to `SUPERADMIN`;
- creates a trigger that grants new permissions to both roles.

The SQL uses `ON CONFLICT DO NOTHING`, so it is safe to run once. EF Core will
not run it again after it is recorded in `__EFMigrationsHistory`.

## 4. Apply migrations from the command line (recommended)

### 4.1. Open the API repository

```powershell
cd C:\Users\JHONATAN\Developer\temgic\pos\api
```

### 4.2. Update the branch

```powershell
git switch develop
git pull --ff-only origin develop
```

### 4.3. Stop the API

If the API is running in a terminal, press `Ctrl+C`.

If you do not have that terminal, stop the process listening on port `5042`:

```powershell
Get-NetTCPConnection -LocalPort 5042 -State Listen -ErrorAction SilentlyContinue |
    ForEach-Object { Stop-Process -Id $_.OwningProcess -Force }
```

### 4.4. Set the environment

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

### 4.5. Check pending migrations

```powershell
dotnet ef migrations list --project src/MiPos.Infrastructure --startup-project src/MiPos.Api
```

Pending migrations are marked with `(Pending)`.

### 4.6. Back up the database (only for destructive migrations)

For `AddBusinessSuperAdmin` this is optional because it only changes data.

For a migration that drops tables, drops columns, or rewrites data, take a
backup first. Adjust the PostgreSQL path, user, and database name:

```powershell
& "C:\Program Files\PostgreSQL\19\bin\pg_dump.exe" `
    -h localhost -U postgres -d mipos -F c `
    -f "C:\backup\mipos_$(Get-Date -Format yyyyMMdd_HHmmss).backup"
```

Do not commit backups or credentials to the repository.

### 4.7. Apply the pending migrations

All pending migrations:

```powershell
dotnet ef database update --project src/MiPos.Infrastructure --startup-project src/MiPos.Api
```

A single, specific migration:

```powershell
dotnet ef database update 20261210222934_AddBusinessSuperAdmin `
    --project src/MiPos.Infrastructure --startup-project src/MiPos.Api
```

### 4.8. Verify

```powershell
dotnet ef migrations list --project src/MiPos.Infrastructure --startup-project src/MiPos.Api
```

No migration should be marked `(Pending)`.

You can also inspect the history table in pgAdmin or with `psql`:

```sql
SELECT "MigrationId"
FROM "__EFMigrationsHistory"
ORDER BY "MigrationId";
```

### 4.9. Restart the API and smoke test

```powershell
dotnet run --project src/MiPos.Api --launch-profile http
```

Then check:

```text
http://localhost:5042/health
```

## 5. Apply migrations from Visual Studio

1. Open `MiPos.slnx`.
2. Open **Tools > NuGet Package Manager > Package Manager Console**.
3. Set the environment and run the command:

   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   Update-Database -Project MiPos.Infrastructure -StartupProject MiPos.Api -Verbose
   ```

4. Verify that the output shows the migration being applied and finishes
   without errors.

If the Package Manager Console cannot find the connection string, use the
command-line workflow from section 4. The CLI loads the user secrets more
reliably.

## 6. Routine when the backend developer adds migrations

Repeat this checklist after pulling new changes from `develop`:

- [ ] `git switch develop`
- [ ] `git pull --ff-only origin develop`
- [ ] Check for new files in `src/MiPos.Infrastructure/Persistence/Migrations/`
- [ ] Stop the API
- [ ] `$env:ASPNETCORE_ENVIRONMENT = "Development"`
- [ ] `dotnet ef migrations list --project src/MiPos.Infrastructure --startup-project src/MiPos.Api`
- [ ] If the model changed without a migration, run `has-pending-model-changes` (see section 7)
- [ ] If the migration is destructive, take a backup
- [ ] `dotnet ef database update --project src/MiPos.Infrastructure --startup-project src/MiPos.Api`
- [ ] Verify that no migration is `(Pending)`
- [ ] Restart the API and test `/health` and login
- [ ] For Render, coordinate with the backend developer (see section 9)

## 7. Model changes without a migration

If the backend developer changed entities but did not add a migration,
`database update` will not create the new schema. Check with:

```powershell
dotnet ef migrations has-pending-model-changes `
    --project src/MiPos.Infrastructure --startup-project src/MiPos.Api
```

If the command reports pending changes, ask the backend developer to add the
migration. Do not create migrations manually unless you own the model change.

## 8. Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection is required` | `ASPNETCORE_ENVIRONMENT` is not `Development`, or user secrets are missing | Set the environment variable; run `dotnet user-secrets list --project src/MiPos.Api` |
| `database does not exist` | The database name or connection string is wrong, or the database was not created | Create the database or fix the connection string |
| `relation already exists` | The database was changed outside EF migrations (`EnsureCreated`, manual SQL, etc.) | Inspect `__EFMigrationsHistory`; do not delete the database without confirming |
| `dotnet ef` is not recognized | The global tool is not installed or is not on `PATH` | `dotnet tool install --global dotnet-ef` |
| Build fails with a file-in-use error | The API is running and holding the output DLLs | Stop the API and retry |
| Migration fails halfway | Constraint, data, or SQL error | Read the error, fix the cause, and retry. Restore the backup if the migration is not transactional |
| Migration is marked as applied but the object does not exist | The history table and the actual schema diverged | Ask the backend developer before editing `__EFMigrationsHistory` |

Never edit a migration that was already applied to a shared database. Create a
new migration instead.

If a migration was applied and later reverted from the repository, its row can
remain in `__EFMigrationsHistory`. Do not delete history rows without
understanding the current schema state.

## 9. Production and Render

`dotnet ef database update` only affects the database configured in your local
user secrets.

The Render database is a different database. Local commands do not migrate it.
The backend developer or the deployment pipeline must apply migrations there.
Ask the backend developer how migrations are applied on deploy (startup,
CI job, or manual command).

Do not point local EF commands at the Render database unless the backend
developer explicitly asks you to and you have a recent backup.

## 10. Command reference

| Task | Command |
| --- | --- |
| List migrations and pending state | `dotnet ef migrations list --project src/MiPos.Infrastructure --startup-project src/MiPos.Api` |
| Apply all pending migrations | `dotnet ef database update --project src/MiPos.Infrastructure --startup-project src/MiPos.Api` |
| Apply one migration | `dotnet ef database update <MigrationName> --project src/MiPos.Infrastructure --startup-project src/MiPos.Api` |
| Check model changes without migration | `dotnet ef migrations has-pending-model-changes --project src/MiPos.Infrastructure --startup-project src/MiPos.Api` |
| List user secrets | `dotnet user-secrets list --project src/MiPos.Api` |
| Start the API | `dotnet run --project src/MiPos.Api --launch-profile http` |
| Health check | `http://localhost:5042/health` |

## 11. Security notes

- The connection string belongs in user secrets, never in Git.
- Do not paste passwords into commands that are stored in shell history.
- Do not commit database backups.
- Do not run production migrations from a local machine without explicit
  authorization and a backup.
