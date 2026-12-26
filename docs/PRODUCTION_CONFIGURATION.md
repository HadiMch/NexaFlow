# NexaFlow Production Configuration Reference

All secret values must be injected through a secure secret-management mechanism.

Do not commit real credentials or production configuration files.

## Database

| Configuration | Purpose |
|---|---|
| ConnectionStrings:DefaultConnection | PostgreSQL connection |

## Global ASP.NET Core Data Protection

| Configuration | Purpose |
|---|---|
| DataProtection:KeyDirectory | Persistent global key ring |
| DataProtection:CertificatePath | Certificate file |
| DataProtection:CertificatePassword | Secret certificate password |

## Independent encryption providers

| Configuration section | Key directory | Certificate path | Password |
|---|---|---|---|
| AccountRegistrationKeys | KeyDirectory | CertificatePath | CertificatePassword |
| AiConversationKeys | KeyDirectory | CertificatePath | CertificatePassword |
| AccountMfaKeys | KeyDirectory | CertificatePath | CertificatePassword |
| WorkspaceInvitationKeys | KeyDirectory | CertificatePath | CertificatePassword |

Each provider has its own application name and persistent key ring.

HistoricalCertificates must be preserved and configured according to the corresponding provider's certificate rotation implementation.

## Hosting and networking

| Configuration | Purpose |
|---|---|
| AllowedHosts | Explicit public API hosts |
| Cors:AllowedOrigins | HTTPS frontend origins |
| ForwardedHeaders:KnownProxies | Trusted reverse proxy addresses |

Production CORS origins must use HTTPS and match AllowedHosts.

## Email

Section: Email

- Enabled
- Host
- Port
- Username
- Password
- FromAddress
- FromName
- TimeoutSeconds

SMTP remains supported for compatible deployments.

The Railway production deployment uses GmailApi as its
email transport, with dedicated send-only OAuth authorization.

Store GmailClientId, GmailClientSecret and GmailRefreshToken
in the existing protected server-side secret configuration.
Do not expose these credentials to the frontend.

Monitor delivery failures and OAuth refresh-token validity.

## External authentication

Section: ExternalAuthentication

Providers:

- Google
- Microsoft

Each provider supports:

- Enabled
- ClientId
- ClientSecret

Configure provider callback URLs in the corresponding identity provider console.

## Workspace invitation delivery

Section: WorkspaceInvitationDelivery

Configure Enabled and review:

- PollingIntervalSeconds
- MaxAttempts
- InitialRetryDelaySeconds
- MaxRetryDelaySeconds
- LeaseDurationSeconds
- BatchSize
- TerminalRetentionDays

## Account security notifications

Section: AccountSecurityNotifications

Configure Enabled and review:

- PollingIntervalSeconds
- MaxAttempts
- InitialRetryDelaySeconds
- MaxRetryDelaySeconds
- LeaseDurationSeconds
- BatchSize
- DeliveredRetentionDays
- FailedRetentionDays

## Account security

Section: AccountSecurity

Review:

- FrontendBaseUrl
- EmailChangeExpirationMinutes
- PasswordResetExpirationMinutes
- PasswordResetCooldownMinutes
- PasswordResetEnabled

## Profile photos

Section: AccountProfilePhoto

Configure StoragePath as durable persistent storage.

## AI integration

Section: Groq

Configure ApiKey through a protected secret source.

Review the configured model and provider availability before enabling AI features.

## Docker environment variables

ASP.NET Core supports double underscores as configuration separators.

Examples:

- DataProtection__KeyDirectory
- DataProtection__CertificatePath
- DataProtection__CertificatePassword
- ConnectionStrings__DefaultConnection
- Cors__AllowedOrigins__0
- AllowedHosts

Do not put passwords or certificate private keys into Dockerfile ENV instructions.

Use Docker secrets or an equivalent protected secret-management system.

## Docker encryption certificates and secrets

The Docker image provisions persistent directories for:

- Global Data Protection.
- Account registration encryption.
- AI conversation encryption.
- Account MFA encryption.
- Workspace invitation encryption.
- Account profile photos.

The four independent encryption providers require their own active
certificate paths and passwords.

The global Data Protection provider also requires its certificate
password.

Provide certificate passwords through the deployment platform's
secret-management facility. Never bake passwords or private
certificates into the Docker image.

The Railway entrypoint provisions the five PFX certificates
under `/var/lib/nexaflow/secrets` with restricted access.

The protected runtime JSON configuration is provisioned at
`/run/secrets/nexaflow-secrets.json`.

Certificate material remains root-owned and readable by the
application group. Secret values must never enter source control.

Persist all five encryption key directories across container
replacements and deployments. Back up these directories together
with their corresponding certificates.

Configure historical certificate collections through the appropriate
configuration sections when rotating certificates. Retain old
certificates until existing encrypted data has been safely migrated
or its retention period has ended.

See [Railway production runbook](RAILWAY_PRODUCTION_RUNBOOK.md).
