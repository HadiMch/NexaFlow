#!/bin/sh
set -eu
umask 077

echo "Initializing NexaFlow production secrets..."

: "${NEXAFLOW_SECRETS_DIR:=/var/lib/nexaflow/secrets}"

mkdir -p "$NEXAFLOW_SECRETS_DIR" /run/secrets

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

    if ! printf '%s' "$value" | base64 --decode > "$path"; then
        echo "Secret decoding failed: $name" >&2
        exit 1
    fi

    if [ ! -s "$path" ]; then
        echo "Decoded secret is empty: $name" >&2
        exit 1
    fi

    chown root:1654 "$path"
    chmod 640 "$path"
}

write_secret NEXAFLOW_SECRET_DATAPROTECTION_B64 \
    "$NEXAFLOW_SECRETS_DIR/nexaflow-dataprotection.pfx" \
    "${NEXAFLOW_SECRET_DATAPROTECTION_B64:-}"

write_secret NEXAFLOW_SECRET_REGISTRATION_B64 \
    "$NEXAFLOW_SECRETS_DIR/nexaflow-account-registration.pfx" \
    "${NEXAFLOW_SECRET_REGISTRATION_B64:-}"

write_secret NEXAFLOW_SECRET_AI_B64 \
    "$NEXAFLOW_SECRETS_DIR/nexaflow-ai-conversations.pfx" \
    "${NEXAFLOW_SECRET_AI_B64:-}"

write_secret NEXAFLOW_SECRET_MFA_B64 \
    "$NEXAFLOW_SECRETS_DIR/nexaflow-account-mfa.pfx" \
    "${NEXAFLOW_SECRET_MFA_B64:-}"

write_secret NEXAFLOW_SECRET_INVITATIONS_B64 \
    "$NEXAFLOW_SECRETS_DIR/nexaflow-workspace-invitations.pfx" \
    "${NEXAFLOW_SECRET_INVITATIONS_B64:-}"

write_secret NEXAFLOW_SECRET_CONFIG_B64 \
    /run/secrets/nexaflow-secrets.json \
    "${NEXAFLOW_SECRET_CONFIG_B64:-}"

unset NEXAFLOW_SECRET_DATAPROTECTION_B64
unset NEXAFLOW_SECRET_REGISTRATION_B64
unset NEXAFLOW_SECRET_AI_B64
unset NEXAFLOW_SECRET_MFA_B64
unset NEXAFLOW_SECRET_INVITATIONS_B64
unset NEXAFLOW_SECRET_CONFIG_B64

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

# Certificate material must remain root-owned.
# The application receives read-only group access.
if [ "$NEXAFLOW_SECRETS_DIR" != "/var/lib/nexaflow/secrets" ]; then
    echo "Unexpected production secrets directory." >&2
    exit 1
fi

chown root:1654 "$NEXAFLOW_SECRETS_DIR"

find "$NEXAFLOW_SECRETS_DIR" -type d -exec chown root:1654 {} \;
find "$NEXAFLOW_SECRETS_DIR" -type f -exec chown root:1654 {} \;

find "$NEXAFLOW_SECRETS_DIR" -type d -exec chmod 750 {} \;
find "$NEXAFLOW_SECRETS_DIR" -type f -exec chmod 640 {} \;

chown root:1654 /run/secrets
chown root:1654 /run/secrets/nexaflow-secrets.json
chmod 750 /run/secrets
chmod 640 /run/secrets/nexaflow-secrets.json

: "${ConnectionStrings__DefaultConnection:?Production database connection is required}"

export DOTNET_BUNDLE_EXTRACT_BASE_DIR=/var/lib/nexaflow/bundle-extract

echo "Applying production database migrations..."

setpriv --no-new-privs --reuid=1654 --regid=1654 --clear-groups \
    /app/efbundle \
    --connection "$ConnectionStrings__DefaultConnection"

echo "Production database migrations completed."

exec setpriv --no-new-privs --reuid=1654 --regid=1654 --clear-groups \
    dotnet NexaFlow.API.dll