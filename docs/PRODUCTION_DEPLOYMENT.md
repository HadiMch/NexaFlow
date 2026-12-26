# NexaFlow Production Deployment Guide

## 1. Deployment status

This guide documents the production deployment requirements.

Completing the guide does not independently certify a production deployment.

## 2. Runtime architecture

NexaFlow consists of:

- React and Vite frontend.
- ASP.NET Core 10 API.
- PostgreSQL database.
- Persistent cryptographic key storage.
- External email delivery.
- Optional Google and Microsoft authentication.
- Optional Groq AI integration.

The production frontend must communicate with the API through HTTPS.

## 3. Required infrastructure

Provision:

- A supported .NET 10 runtime or container.
- A production PostgreSQL database.
- HTTPS certificates and a trusted reverse proxy.
- Persistent writable storage for encryption key rings.
- Persistent writable profile-photo storage.
- Protected certificate files and secret injection.
- Protected credentials for the configured email transport.
- OAuth credentials if external authentication is enabled.

## 4. Persistent storage

The following data must survive container replacement:

- ASP.NET Core Data Protection keys.
- Account registration encryption keys.
- MFA encryption keys.
- Workspace invitation encryption keys.
- AI conversation encryption keys.
- Account profile photos.

Use separate directories for the independently configured encryption providers.

Do not store private keys or PFX certificates inside the application image.

Restrict filesystem permissions to the application identity.

Back up key rings and certificates securely. Test restoration before relying on backups.

## 5. Reverse proxy

Configure the reverse proxy to:

- Terminate HTTPS.
- Forward requests to the API.
- Forward the HTTPS scheme at the trusted platform boundary.
- Preserve the configured public application host.
- Restrict access to trusted upstreams.

The Railway production configuration consumes forwarded scheme
information, not forwarded client IP or forwarded host headers.

Do not trust arbitrary forwarded headers from public clients.
Review this trust boundary before changing hosting providers.

## 6. Frontend routing

The frontend uses /api as its Axios base path.

Configure the production web server or reverse proxy to route /api requests to the backend.

Serve the frontend over HTTPS.

Configure explicit production CORS origins and matching AllowedHosts entries.

## 7. Database deployment

Use a dedicated production database and restricted database credentials.

Before applying migrations:

1. Verify the database target.
2. Take a recoverable backup.
3. Review pending migrations.
4. Apply migrations through the deployment procedure.
5. Verify the resulting schema.
6. Test application connectivity.

Never use the automated test database as the production database.

## 8. Background workers

Configure email delivery and notification workers deliberately.

Verify:

- Configured email transport connectivity and authorization.
- Retry behavior.
- Worker availability.
- Persistent outbox state.
- Monitoring of failed and delayed deliveries.

## 9. Release acceptance

Before public deployment, verify:

- Production environment configuration.
- Persistent encryption key storage.
- Certificate loading and restoration.
- HTTPS and trusted proxy configuration.
- Database backup and recovery.
- Email and OAuth flows where enabled.
- Profile-photo persistence.
- Logging and monitoring.
- Rollback procedure.

Record the deployment environment, release version and verification evidence.

## 10. Rollback procedure

Before each release, preserve the previously deployed application image
and record its release identifier.

If a release must be rolled back:

1. Stop or isolate the affected application deployment.
2. Identify the last known-good application release.
3. Verify database schema compatibility with that release.
4. Restore the previous application image.
5. Preserve existing encryption key rings and historical certificates.
6. Preserve profile-photo storage and uploaded files.
7. Restore the database from a verified backup only when required
   by the recovery plan.
8. Verify application startup, authentication, database connectivity,
   email delivery and critical account operations.
9. Record the incident, recovery actions and final verification.

Do not delete persistent storage or cryptographic keys during rollback.

Do not reverse database migrations blindly. Database restoration and
application rollback must follow the approved recovery procedure.

See [Railway production runbook](RAILWAY_PRODUCTION_RUNBOOK.md).
