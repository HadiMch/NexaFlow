# NexaFlow Database Operations Runbook

## 1. Database separation

Maintain separate databases for:

- Local development.
- Automated integration testing.
- Production.

Never run integration tests against production.

## 2. Before migration

1. Confirm the active environment.
2. Confirm the database hostname and database name.
3. Verify database permissions.
4. Review pending EF Core migrations.
5. Create and verify a database backup.
6. Review migration SQL for destructive changes.

## 3. Migration review

From the repository root:

```powershell
dotnet ef migrations list --project NexaFlow.API
```

Generate a migration script for review:

```powershell
dotnet ef migrations script --project NexaFlow.API --configuration Release --output .\migration-review.sql
```

Inspect the generated SQL before deployment.

## 4. Applying migrations

Apply migrations using the approved deployment process and explicitly verified production connection configuration.

Do not put production passwords in command history.

## 5. Backup and recovery

Maintain:

- Scheduled database backups.
- Retention policies.
- Encrypted backup storage.
- Documented recovery credentials.
- Tested restoration procedures.

A backup is not considered verified until restoration has been tested.

## 6. Encryption dependencies

Database recovery alone may be insufficient.

Restore the associated encryption key rings and required historical certificates.

Preserve the application names and protector purposes used by the application.

Do not discard old certificates while encrypted data may still depend on them.

## 7. Recovery acceptance

Record:

- Backup timestamp.
- Database version.
- Migration state.
- Restored key-ring state.
- Certificate availability.
- Application startup result.
- Successful application-level verification.

Never report a successful recovery without an actual restoration test.