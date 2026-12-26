import api from "./api";

export type ExternalAuthenticationProvider =
  | "google"
  | "microsoft";

export interface ExternalAuthenticationLinkedAccount {
  provider: ExternalAuthenticationProvider;
  displayName: string;
}

export interface ExternalAuthenticationProviders {
  google: boolean;
  microsoft: boolean;
}

function isValidReturnPath(value: string): boolean {
  return (
    value.startsWith("/") &&
    !value.startsWith("//") &&
    !value.startsWith("/\\") &&
    !Array.from(value).some(
      (character) =>
        character.charCodeAt(0) <= 0x1f || character === "\\",
    )
  );
}

function isValidLinkLaunchUrl(
  value: unknown,
  provider: ExternalAuthenticationProvider,
): value is string {
  if (typeof value !== "string") return false;

  const prefix =
    `/api/auth/external/${provider}/link/launch/`;

  if (!value.startsWith(prefix)) return false;

  return /^[0-9a-f]{32}$/i.test(value.slice(prefix.length));
}

export const externalAuthenticationService = {
  async getProviders(): Promise<ExternalAuthenticationProviders> {
    const response = await api.get<unknown>(
      "/auth/external/providers",
    );

    const data = response.data;

    if (
      typeof data !== "object" ||
      data === null ||
      !("google" in data) ||
      !("microsoft" in data) ||
      typeof data.google !== "boolean" ||
      typeof data.microsoft !== "boolean"
    ) {
      throw new Error(
        "Invalid external authentication configuration.",
      );
    }

    return {
      google: data.google,
      microsoft: data.microsoft,
    };
  },

  async listLinkedAccounts(): Promise<
    ExternalAuthenticationLinkedAccount[]
  > {
    const response = await api.get<unknown>(
      "/auth/external/linked",
    );

    if (!Array.isArray(response.data)) {
      throw new Error(
        "Invalid linked external authentication response.",
      );
    }

    return response.data.map(
      (item): ExternalAuthenticationLinkedAccount => {
        if (typeof item !== "object" || item === null) {
          throw new Error(
            "Invalid linked external authentication response.",
          );
        }

        const record = item as Record<string, unknown>;

        const provider =
          typeof record.provider === "string"
            ? record.provider.toLowerCase()
            : "";

        if (
          (provider !== "google" &&
            provider !== "microsoft") ||
          typeof record.displayName !== "string" ||
          !record.displayName.trim()
        ) {
          throw new Error(
            "Invalid linked external authentication response.",
          );
        }

        return {
          provider,
          displayName: record.displayName,
        };
      },
    );
  },

  async startLink(
    provider: ExternalAuthenticationProvider,
    returnPath: string,
  ): Promise<string> {
    if (!isValidReturnPath(returnPath)) {
      throw new Error("Invalid authentication return path.");
    }

    const response = await api.post<unknown>(
      `/auth/external/${provider}/link?returnPath=${encodeURIComponent(returnPath)}`,
    );

    const data = response.data;

    if (
      typeof data !== "object" ||
      data === null ||
      !("launchUrl" in data) ||
      !isValidLinkLaunchUrl(data.launchUrl, provider)
    ) {
      throw new Error("Invalid external authentication launch URL.");
    }

    return data.launchUrl;
  },

  async unlink(
    provider: ExternalAuthenticationProvider,
  ): Promise<void> {
    await api.delete(
      `/auth/external/${encodeURIComponent(provider)}/link`,
    );
  },

  start(
    provider: ExternalAuthenticationProvider,
    rememberMe: boolean,
    returnPath: string,
  ): void {
    if (!isValidReturnPath(returnPath)) {
      throw new Error("Invalid authentication return path.");
    }

    const query = new URLSearchParams();
    query.set("returnPath", returnPath);

    if (rememberMe) {
      query.set("rememberMe", "true");
    }

    window.location.assign(
      `/api/auth/external/${provider}/start?${query.toString()}`,
    );
  },
};
