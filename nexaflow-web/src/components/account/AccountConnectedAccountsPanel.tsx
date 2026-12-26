import Modal from "../ui/Modal";
import SecurityProviderLogo from "./SecurityProviderLogo";
import { useCallback, useEffect, useState } from "react";
import { isAxiosError } from "axios";
import { Link2, RefreshCw } from "lucide-react";

import Button from "../ui/Button";
import {
  externalAuthenticationService,
  type ExternalAuthenticationProvider,
  type ExternalAuthenticationLinkedAccount,
  type ExternalAuthenticationProviders,
} from "../../services/externalAuthenticationService";

const providerDetails = [
  {
    id: "google",
    label: "Google",
    description: "Connect your Google account for convenient sign-in.",
  },
  {
    id: "microsoft",
    label: "Microsoft",
    description: "Connect your Microsoft account for convenient sign-in.",
  },
] as const;

function getUnlinkErrorMessage(error: unknown): string {
  if (isAxiosError(error)) {
    const data: unknown = error.response?.data;

    if (
      typeof data === "object" &&
      data !== null &&
      "code" in data &&
      data.code === "LastAuthenticationMethod"
    ) {
      return "Add a password, another connected provider, or a passkey before disconnecting this account.";
    }

    if (error.response?.status === 409) {
      return "This account cannot be disconnected because of a security conflict.";
    }

    if (error.response?.status === 404) {
      return "This provider is no longer connected. Refresh your account settings.";
    }
  }

  return "Unable to disconnect this account. Please try again.";
}

interface AccountConnectedAccountsPanelProps {
  onCountChange?: (count: number | null) => void;
}

export default function AccountConnectedAccountsPanel({
  onCountChange,
}: AccountConnectedAccountsPanelProps = {}) {
  const [providers, setProviders] =
    useState<ExternalAuthenticationProviders>({
      google: false,
      microsoft: false,
    });

  const [linkedAccounts, setLinkedAccounts] =
    useState<ExternalAuthenticationLinkedAccount[]>([]);

  const [loading, setLoading] = useState(true);
  const [busyProvider, setBusyProvider] =
    useState<ExternalAuthenticationProvider | null>(null);

  const [pendingUnlink, setPendingUnlink] =
    useState<ExternalAuthenticationProvider | null>(null);

  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  useEffect(() => {
    onCountChange?.(
      loading || error ? null : linkedAccounts.length,
    );
  }, [loading, error, linkedAccounts.length, onCountChange]);

  const reload = useCallback(async () => {
    setLoading(true);
    setError("");

    try {
      const [availability, linked] = await Promise.all([
        externalAuthenticationService.getProviders(),
        externalAuthenticationService.listLinkedAccounts(),
      ]);

      setProviders(availability);
      setLinkedAccounts(linked);
    } catch {
      setError(
        "Unable to load connected accounts. Please try again.",
      );
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    let cancelled = false;

    const loadInitialAccounts = async () => {
      try {
        const [availability, linked] = await Promise.all([
          externalAuthenticationService.getProviders(),
          externalAuthenticationService.listLinkedAccounts(),
        ]);

        if (cancelled) return;

        setProviders(availability);
        setLinkedAccounts(linked);
      } catch {
        if (!cancelled) {
          setError(
            "Unable to load connected accounts. Please try again.",
          );
        }
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    };

    void loadInitialAccounts();

    return () => {
      cancelled = true;
    };
  }, []);

  async function connect(provider: ExternalAuthenticationProvider) {
    if (busyProvider !== null) return;

    setBusyProvider(provider);
    setError("");
    setSuccess("");

    try {
      const launchUrl =
        await externalAuthenticationService.startLink(
          provider,
          "/security",
        );

      window.location.assign(launchUrl);
    } catch {
      setError(
        `Unable to start ${provider} account linking. Please try again.`,
      );
      setBusyProvider(null);
    }
  }

  async function confirmUnlink(
    provider: ExternalAuthenticationProvider,
  ) {
    if (busyProvider !== null) return;

    setBusyProvider(provider);
    setError("");
    setSuccess("");

    try {
      await externalAuthenticationService.unlink(provider);

      setLinkedAccounts((current) =>
        current.filter((account) => account.provider !== provider),
      );

      const label =
        providerDetails.find((item) => item.id === provider)?.label ??
        provider;

      setSuccess(`${label} was disconnected successfully.`);
      setPendingUnlink(null);
    } catch (cause) {
      setError(getUnlinkErrorMessage(cause));
    } finally {
      setBusyProvider(null);
    }
  }

  return (
    <section className="nf-surface space-y-5 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <Link2 size={23} className="text-indigo-500" />

        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Connected accounts
          </h2>

          <p className="nf-text-muted text-sm">
            Manage the external accounts you can use to sign in to NexaFlow.
          </p>
        </div>
      </header>

      {error && !pendingUnlink && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {success && (
        <p role="status" className="text-sm text-emerald-600 dark:text-emerald-400">
          {success}
        </p>
      )}

      {loading ? (
        <p role="status" className="nf-text-muted text-sm">
          Loading connected accounts...
        </p>
      ) : (
        <div className="space-y-3">
          {providerDetails.map((provider) => {
            const linked = linkedAccounts.find(
              (account) => account.provider === provider.id,
            );

            const available = providers[provider.id];
            const busy = busyProvider === provider.id;

            return (
              <div
                key={provider.id}
                className="nf-security-provider-row"
              >
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div className="min-w-0 flex-1 space-y-1">
                    <div className="nf-security-provider-heading"><div className="nf-security-provider-logo">
                      <SecurityProviderLogo provider={provider.id} />
                    </div><h3 className="nf-text-primary font-semibold">
                      {provider.label}
                    </h3></div>

                    <p className="nf-text-muted text-sm">
                      {provider.description}
                    </p>

                    {linked ? (
                      <p className="text-sm text-emerald-600 dark:text-emerald-400">
                        Connected as {linked.displayName}
                      </p>
                    ) : (
                      <p className="nf-text-muted text-sm">
                        {available ? "Not connected" : "Provider unavailable"}
                      </p>
                    )}
                  </div>

                  {linked ? (
                    <Button
                      variant="outline" className="nf-security-danger"
                      disabled={busyProvider !== null}
                      loading={busy}
                      onClick={() => {
                        setError("");
                        setSuccess("");
                        setPendingUnlink(provider.id);
                      }}
                    >
                      Disconnect
                    </Button>
                  ) : available ? (
                    <Button
                      disabled={busyProvider !== null}
                      loading={busy}
                      onClick={() => void connect(provider.id)}
                    >
                      Connect {provider.label}
                    </Button>
                  ) : null}
                </div>

                {pendingUnlink === provider.id && linked && (
                  <Modal
                    open
                    size="md"
                    title={`Confirm disconnect ${provider.label}`}
                    disableClose={busyProvider !== null}
                    onClose={() => setPendingUnlink(null)}
                  >
                    <div className="space-y-4">
                      {error && (
                        <p role="alert" className="text-sm text-red-500">
                          {error}
                        </p>
                      )}
                    <p className="nf-text-primary text-sm font-semibold">
                      Disconnect {provider.label}?
                    </p>

                    <p className="nf-text-muted text-sm">
                      You will no longer be able to use this provider to
                      sign in to this account.
                    </p>

                    <div className="flex flex-wrap justify-end gap-3">
                      <Button
                        variant="outline"
                        disabled={busyProvider !== null}
                        onClick={() => setPendingUnlink(null)}
                      >
                        Cancel
                      </Button>
<Button variant="danger"
                        disabled={busyProvider !== null}
                        loading={busy}
                        onClick={() => void confirmUnlink(provider.id)}
                      >
                        Confirm disconnect
                      </Button>
                    </div>
                    </div>
                  </Modal>
                )}
              </div>
            );
          })}
        </div>
      )}

      <div className="space-y-3 border-t border-(--nf-border) pt-4">
        <p className="nf-text-muted text-sm">
          NexaFlow protects your last available sign-in method. If a
          provider is your only remaining method, add a password,
          another connected provider, or a passkey before disconnecting it.
        </p>

        <Button
          variant="outline"
          disabled={loading || busyProvider !== null}
          onClick={() => void reload()}
          icon={<RefreshCw size={15} />}
        >
          Refresh connected accounts
        </Button>
      </div>
    </section>
  );
}
