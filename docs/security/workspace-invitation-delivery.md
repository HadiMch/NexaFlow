# Workspace Invitation Delivery Security

## Default configuration

Workspace invitation delivery is disabled by default.
Automated integration tests explicitly disable the hosted worker.

## Production activation requirements

Before enabling invitation delivery:

- Configure a durable ASP.NET Core Data Protection key repository.
- Protect encryption keys at rest.
- Restrict repository access to authorized application identities.
- Keep encryption keys outside the source repository.
- Use consistent application identity across production instances.
- Share the key repository between instances that process the same queue.
- Preserve required historical keys during application upgrades.
- Verify key recovery following application restarts.
- Verify authentication cookies and invitation tokens remain compatible.
- Configure and verify secure SMTP transport.

Changing the existing application discriminator or replacing the
authentication key ring may invalidate existing sessions.

The production key repository and key-encryption mechanism must
be selected according to the actual deployment environment.

Production activation must remain disabled until these requirements
have been implemented and verified.

## Invitation token handling

Invitation tokens are stored as hashes in invitation records.

The delivery queue temporarily retains a Data Protection encrypted
copy of the token. Encryption is scoped to the invitation identifier.

Terminal delivery transitions remove the encrypted token.

Invitation links place verification credentials in the URL fragment.

## Delivery guarantees

Delivery processing uses database-backed leases, bounded retries,
concurrency checks, recovery and reconciliation.

SMTP delivery is at-least-once, not exactly-once.

An interrupted delivery may result in a duplicate email. Recipient
acceptance must independently enforce expiration, authorization,
recipient identity and single-use token consumption.

## Logging

Never log raw invitation tokens, encrypted token contents,
invitation URLs, email message bodies or SMTP credentials.

## Deployment status

Persistent provider compatibility has been tested.

Production key storage, key encryption, restart compatibility
and real SMTP delivery require deployment-specific verification.

## Dedicated invitation encryption provider

Invitation delivery uses a dedicated Data Protection application
identity, separate from authentication cookie protection.

Required configuration:

- WorkspaceInvitationKeys:KeyDirectory
- WorkspaceInvitationKeys:CertificatePath
- WorkspaceInvitationKeys:CertificatePassword

Use a pre-provisioned absolute directory and a password-protected
PKCS#12 certificate containing a valid RSA private key of at least
2048 bits.

Supply the certificate password through secure deployment configuration.
Never commit private keys, certificates containing private keys,
passwords or key-ring files.

Production issuance remains unavailable while delivery is disabled.
Enabled delivery requires successful persistent encryption initialization.

## Certificate rotation

The provider supports an active encryption certificate and up to
ten historical decryption certificates.

Historical certificate configuration:

- WorkspaceInvitationKeys:HistoricalCertificates:0:CertificatePath
- WorkspaceInvitationKeys:HistoricalCertificates:0:CertificatePassword

Additional historical certificates use subsequent array indexes.

Historical certificates must contain suitable RSA private keys.
Expired historical certificates may be retained for decryption.

During rotation:

- Preserve the existing certificate and encrypted key repository.
- Configure the replacement certificate as the active certificate.
- Retain the previous certificate in HistoricalCertificates.
- Verify recovery of existing protected tokens.
- Verify new Data Protection key generation.
- Verify independent provider initialization and application restart.

Existing Data Protection keys are not automatically re-encrypted
when the active certificate changes.

Retain historical certificates until their dependent keys are
safely retired. Never delete the key repository to resolve
certificate errors.

Automated tests verify historical token recovery and explicit
new-key generation with the replacement certificate.

Production rotation procedures require deployment-specific
verification.

## Migration from earlier encryption providers

Tokens queued using an earlier encryption provider are not guaranteed
to be compatible with the dedicated invitation key ring.

Before activation, identify outstanding pending and processing delivery
records and establish a controlled migration or revocation procedure.

Do not send tokens that cannot be recovered securely. Affected
recipients may require newly issued invitations.

## Pagination consistency

Invitation management uses bounded offset pagination with deterministic
ordering and pending invitations prioritized.

Concurrent changes can shift page boundaries. Refreshing the list
returns to the first page. Empty additional pages support recovery
through previous-page navigation or refresh.

## Strict key repository validation

Before generating new encryption keys, the dedicated invitation
provider validates existing persisted keys.

Startup rejects malformed key documents, duplicate identifiers,
unencrypted key material and keys that cannot be recovered.

Historical certificates must remain available while existing
keys depend on them.

Encryption initialization occurs during the hosted-service
starting phase, before normal hosted-service startup.

Repository changes during initialization may require restarting
the application after verifying the repository is consistent.

Do not bypass validation or delete unreadable keys to force
application startup.

## Local development activation

Invitation delivery remains disabled by default.

Keep the certificate and persistent key repository outside
the source repository.

For temporary local activation, supply all four settings
through process-scoped configuration:

- WorkspaceInvitationKeys__KeyDirectory
- WorkspaceInvitationKeys__CertificatePath
- WorkspaceInvitationKeys__CertificatePassword
- WorkspaceInvitationDelivery__Enabled

Supply the password through a secure interactive prompt.
Restore process configuration after stopping the application.

When delivery is disabled, persistent encryption configuration
may remain entirely unconfigured. Do not leave incomplete
certificate configuration in development user secrets.

## Local end-to-end verification

The following workflows were verified on December 1, 2026:

- Real Gmail invitation delivery.
- Independent browser authentication across three accounts.
- Membership creation only after explicit recipient consent.
- Incorrect recipient rejection.
- Invitation acceptance, decline and revocation.
- Invitation replay rejection.
- Duplicate issuance cooldown and pending invitation replacement.
- Member permission restrictions.
- Successful API restart with preserved encryption key fingerprints.
- Invitation acceptance after application restart.
- Terminal delivery token and lease cleanup.

The local database audit confirmed six delivered emails,
two accepted invitations, one declined invitation and three
revoked invitations.

No outstanding deliveries, invalid token hashes or terminal
delivery records retaining protected tokens or leases were found.

Automated tests additionally verify encrypted-token recovery
using independent persistent providers and historical certificates.

Recovery of a real outstanding SMTP delivery across an API
restart has not been exercised in the local browser scenario.

Production deployment requires environment-specific validation.
