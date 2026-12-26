# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Restore dependencies
COPY ["NexaFlow.API/NexaFlow.API.csproj", "NexaFlow.API/"]
RUN dotnet restore "NexaFlow.API/NexaFlow.API.csproj"

# Copy application source
COPY NexaFlow.API/. NexaFlow.API/
COPY docker-entrypoint.sh /src/docker-entrypoint.sh
COPY .nexaflow-build-manifest.sha256 /tmp/nexaflow-build-manifest.sha256

RUN cd /src && sha256sum -c /tmp/nexaflow-build-manifest.sha256

WORKDIR /src/NexaFlow.API

# Install the exact EF Core tooling version
RUN dotnet tool install --global dotnet-ef --version 10.0.16

ENV PATH="/root/.dotnet/tools:${PATH}"

# Publish production API
RUN dotnet publish "NexaFlow.API.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

# Generate migration bundle from the same compiled source
RUN mkdir -p /out \
    && dotnet ef migrations bundle \
        --project NexaFlow.API.csproj \
        --startup-project NexaFlow.API.csproj \
        --configuration Release \
        --no-build \
        --target-runtime linux-x64 \
        --output /out/efbundle

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

ARG SOURCE_TREE_SHA256
LABEL org.opencontainers.image.source-tree-sha256=$SOURCE_TREE_SHA256

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl util-linux \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENV DataProtection__KeyDirectory=/var/lib/nexaflow/data-protection-keys
ENV DataProtection__CertificatePath=/var/lib/nexaflow/secrets/nexaflow-dataprotection.pfx

ENV AccountRegistrationKeys__KeyDirectory=/var/lib/nexaflow/account-registration-keys
ENV AccountRegistrationKeys__CertificatePath=/var/lib/nexaflow/secrets/nexaflow-account-registration.pfx

ENV AiConversationKeys__KeyDirectory=/var/lib/nexaflow/ai-conversation-keys
ENV AiConversationKeys__CertificatePath=/var/lib/nexaflow/secrets/nexaflow-ai-conversations.pfx

ENV AccountMfaKeys__KeyDirectory=/var/lib/nexaflow/account-mfa-keys
ENV AccountMfaKeys__CertificatePath=/var/lib/nexaflow/secrets/nexaflow-account-mfa.pfx

ENV WorkspaceInvitationKeys__KeyDirectory=/var/lib/nexaflow/workspace-invitation-keys
ENV WorkspaceInvitationKeys__CertificatePath=/var/lib/nexaflow/secrets/nexaflow-workspace-invitations.pfx

ENV AccountProfilePhoto__StoragePath=/var/lib/nexaflow/profile-photos

# Persistent storage directories
RUN mkdir -p \
    /var/lib/nexaflow/profile-photos \
    /var/lib/nexaflow/data-protection-keys \
    /var/lib/nexaflow/account-registration-keys \
    /var/lib/nexaflow/ai-conversation-keys \
    /var/lib/nexaflow/account-mfa-keys \
    /var/lib/nexaflow/workspace-invitation-keys \
    && chown -R 1654:1654 /var/lib/nexaflow \
    && chmod -R 750 /var/lib/nexaflow

# Copy API and migration bundle from the same build stage
RUN mkdir -p /var/lib/nexaflow/bundle-extract \
    && chown 1654:1654 /var/lib/nexaflow/bundle-extract \
    && chmod 750 /var/lib/nexaflow/bundle-extract

ENV DOTNET_BUNDLE_EXTRACT_BASE_DIR=/var/lib/nexaflow/bundle-extract
COPY --from=build /app/publish .
COPY --from=build --chown=0:0 /out/efbundle /app/efbundle

RUN chmod 555 /app/efbundle

# Entrypoint provisions certificates and starts the application
USER root

COPY --chown=0:0 docker-entrypoint.sh /usr/local/bin/nexaflow-entrypoint.sh
RUN chmod 700 /usr/local/bin/nexaflow-entrypoint.sh

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=40s --retries=3 \
    CMD curl --fail --silent --show-error --header "Host: nexaflow-production-894fbd1c.up.railway.app" http://127.0.0.1:8080/healthz || exit 1

ENTRYPOINT ["/usr/local/bin/nexaflow-entrypoint.sh"]