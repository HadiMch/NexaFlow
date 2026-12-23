#!/bin/sh
set -eu
umask 077

echo "Validating mounted production secrets..."

for file in \
  /run/secrets/nexaflow-dataprotection.pfx \
  /run/secrets/nexaflow-account-registration.pfx \
  /run/secrets/nexaflow-ai-conversations.pfx \
  /run/secrets/nexaflow-account-mfa.pfx \
  /run/secrets/nexaflow-workspace-invitations.pfx \
  /run/secrets/nexaflow-secrets.json
do
    if [ ! -s "$file" ] || [ ! -r "$file" ]; then
        echo "Required mounted secret is missing or unreadable: $file" >&2
        exit 1
    fi
done

echo "Mounted production secrets verified."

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

echo "Production database migrations completed successfully."

exec setpriv --no-new-privs --reuid=1654 --regid=1654 --clear-groups \
    dotnet NexaFlow.API.dll