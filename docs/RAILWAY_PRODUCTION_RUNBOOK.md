# NexaFlow Railway Production Runbook

## Deployment architecture

- Frontend service: NexaFlow-Web
- Backend service: NexaFlow
- Database service: Postgres
- Environment: production
- Public application: https://nexaflow.up.railway.app
- Backend health endpoint:
  https://nexaflow-production-894fbd1c.up.railway.app/healthz

The frontend uses Caddy in server mode and routes /api requests
to the backend over Railway private networking.

The frontend API base URL is /api.

Authentication responses must not be cached.

## Secret management

Credentials are managed outside the repository.

NEXAFLOW_SECRET_CONFIG_B64 contains protected server configuration.
Base64 is an encoding, not encryption. Confidentiality depends on
the deployment platform's secret-management and access controls.

Never publish, log or commit its decoded contents.

The production entrypoint provisions the five encryption certificates
and persistent key directories.

Preserve certificate passwords, private keys, historical certificates
and all corresponding key rings during deployments and recovery.

## Account security

Production features include:

- Email registration and verification.
- Password recovery.
- Authenticator MFA and recovery codes.
- Passkeys with the production relying-party domain.
- Google and Microsoft sign-in.
- Connected-account management.
- Workspace invitations and security notifications.
- Session management and revocation.

Google and Microsoft production callback URLs:

https://nexaflow.up.railway.app/api/auth/external/callback/google

https://nexaflow.up.railway.app/api/auth/external/callback/microsoft

Use separate OAuth credentials for development, production sign-in
and Gmail email transport.

Monitor credential expiration and rotate secrets securely.

## Email delivery

Production uses the Gmail HTTPS API with send-only OAuth permission.

The transport refreshes access tokens using its protected refresh token.

SMTP compatibility is retained.

Monitor provider quotas, refresh-token revocation and delivery failures.

## AI Studio

Production uses Groq with server-side API credentials.

The complete AI Studio requires:

- AiConversations__Enabled=true
- AiConversations__StreamingEnabled=true
- AiConversations__BusinessContextEnabled=true

Persistent conversations require the dedicated AI encryption provider.

Workspace statistics are excluded unless the user explicitly
authorizes their inclusion in a request.

Messages and eligible conversation history may be processed by Groq.

Review provider quotas and application usage limits before increasing
public demo traffic.

## Deployment procedure

1. Review source changes and security checks.
2. Verify recoverable backups before database-changing releases.
3. Deploy the backend using Railway CLI.
4. Wait for successful deployment and verify backend health.
5. Deploy the frontend when frontend source changes require it.
6. Verify same-origin API routing.
7. Verify critical authentication and application flows.
8. Record the successful deployment identifiers.

## Availability

Railway service sleeping may cause a temporary HTTP 502 response
when the frontend initially contacts the private backend.

Review service availability and hosting costs before changing
the current resource or billing configuration.

## Recovery requirements

Maintain encrypted backups of:

- PostgreSQL production data.
- All five encryption key rings.
- Active and required historical certificates.
- Certificate passwords and protected service configuration.
- Persistent profile photos.

Restore databases into an isolated environment for recovery testing.

Do not overwrite production data during a recovery drill.

A successful database restoration alone does not establish
successful application-level cryptographic recovery.

## Production acceptance

December 26, 2026:

- Registration and password recovery accepted.
- MFA, passkeys and external authentication accepted.
- Security records verified in PostgreSQL.
- Application pages accepted.
- Complete AI Studio accepted at Step 646AO2034.

Backup restoration and final repository regression require
separate recorded verification.

## Verified recovery drill

December 26, 2026:

- Production database backup encrypted and integrity checked.
- Persistent storage and service configuration backups encrypted.
- Database restored into an isolated PostgreSQL 18 container.
- All 49 applied migrations and 36 tables verified.
- Two verified accounts and one AI conversation restored.
- All five encryption key rings and certificates restored.
- Actual production encryption providers initialized.
- Existing AI conversation titles and messages decrypted successfully.
- Existing enabled MFA authenticator material recovered successfully.
- No production data overwritten.
- Temporary recovery environments removed.

Recovery drill limitations:

- Local backups use Windows current-user DPAPI protection.
- Database and filesystem backups were captured separately.
- Portable off-site disaster recovery and complete application
  failover testing remain operational requirements.

## Final Phase 6 release verification

December 26, 2026:

- Backend automated regression: 4,227 passed.
- Frontend automated regression: 1,840 passed across 264 test files.
- Total automated regression: 6,067 passed, zero failures.
- Two live SMTP smoke-test classes excluded from automated regression.
- Production Gmail HTTPS delivery verified separately.
- Dependency vulnerability screening: zero findings.
- Staged secret screening: zero findings.
- Production source manifest: 777 verified entries.
- Backend compilation, frontend lint and production build passed.
- Isolated database, filesystem and cryptographic recovery passed.
- Production browser acceptance completed.
