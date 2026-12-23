#!/bin/sh
set -eu
umask 077

echo "Initializing NexaFlow production secrets..."

mkdir -p /run/secrets
chown root:1654 /run/secrets
chmod 750 /run/secrets

write_secret() {
    name="$1"
    path="$2"
    value="$3"

    if [ -z "$value" ]; then
        echo "Required production secret is missing: $name" >&2
        exit 1
    fi

    printf '%s' "$value" | base64 --decode > "$path"

    if [ ! -s "$path" ]; then
        echo "Secret decoding failed: $name" >&2
        exit 1
    fi

    chown root:1654 "$path"
    chmod 640 "$path"
}

write_secret NEXAFLOW_DATAPROTECTION_PFX_BASE64 \
    /run/secrets/nexaflow-dataprotection.pfx \
    "${NEXAFLOW_DATAPROTECTION_PFX_BASE64:-}"

write_secret NEXAFLOW_REGISTRATION_PFX_BASE64 \
    /run/secrets/nexaflow-account-registration.pfx \
    "${NEXAFLOW_REGISTRATION_PFX_BASE64:-}"

write_secret NEXAFLOW_AI_PFX_BASE64 \
    /run/secrets/nexaflow-ai-conversations.pfx \
    "${NEXAFLOW_AI_PFX_BASE64:-}"

write_secret NEXAFLOW_MFA_PFX_BASE64 \
    /run/secrets/nexaflow-account-mfa.pfx \
    "${NEXAFLOW_MFA_PFX_BASE64:-}"

write_secret NEXAFLOW_INVITATIONS_PFX_BASE64 \
    /run/secrets/nexaflow-workspace-invitations.pfx \
    "${NEXAFLOW_INVITATIONS_PFX_BASE64:-}"

write_secret NEXAFLOW_SECRETS_JSON_BASE64 \
    /run/secrets/nexaflow-secrets.json \
    "${NEXAFLOW_SECRETS_JSON_BASE64:-}"

echo "Production secret files initialized."

mkdir -p \
    /var/lib/nexaflow/profile-photos \
    /var/lib/nexaflow/data-protection-keys \
    /var/lib/nexaflow/account-registration-keys \
    /var/lib/nexaflow/ai-conversation-keys \
    /var/lib/nexaflow/account-mfa-keys \
    /var/lib/nexaflow/workspace-invitation-keys \
    /var/lib/nexaflow/bundle-extract

chown -R 1654:1654 /var/lib/nexaflow

find /var/lib/nexaflow -type d -exec chmod 750 {} \;
find /var/lib/nexaflow -type f -exec chmod 640 {} \;

: "${ConnectionStrings__DefaultConnection:?Production database connection is required}"

export DOTNET_BUNDLE_EXTRACT_BASE_DIR=/var/lib/nexaflow/bundle-extract

echo "Applying production database migrations..."

setpriv --no-new-privs --reuid=1654 --regid=1654 --clear-groups \
    /app/efbundle \
    --connection "$ConnectionStrings__DefaultConnection"

echo "Production database migrations completed."

exec setpriv --no-new-privs --reuid=1654 --regid=1654 --clear-groups \
    dotnet NexaFlow.API.dll