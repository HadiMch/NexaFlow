import { useCallback, useEffect, useState } from "react";
import { Fingerprint, Plus, RefreshCw, Trash2 } from "lucide-react";

import Button from "../ui/Button";
import {
  accountPasskeyService,
  type PasskeySummary,
} from "../../services/accountPasskeyService";

function formatDate(value: string | null): string {
  if (!value) return "Never";

  const date = new Date(value);

  if (Number.isNaN(date.getTime())) return "Not available";

  return new Intl.DateTimeFormat(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(date);
}

export default function AccountPasskeysPanel() {
  const [passkeys, setPasskeys] = useState<PasskeySummary[]>([]);
  const [name, setName] = useState("");
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editingName, setEditingName] = useState("");
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [pendingRevocation, setPendingRevocation] = useState<PasskeySummary | null>(null);

  const supported = accountPasskeyService.isSupported();

  const reload = useCallback(async () => {
    setLoading(true);
    setError("");

    try {
      setPasskeys(await accountPasskeyService.list());
    } catch {
      setError("Unable to load your passkeys. Please try again.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    let active = true;

    accountPasskeyService
      .list()
      .then((items) => {
        if (active) {
          setPasskeys(items);
        }
      })
      .catch(() => {
        if (active) {
          setError("Unable to load your passkeys. Please try again.");
        }
      })
      .finally(() => {
        if (active) {
          setLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, []);

  async function enroll() {
    if (busy || !name.trim()) return;

    if (name.trim().length > 100) {
      setError("Passkey names cannot exceed 100 characters.");
      return;
    }

    setBusy(true);
    setError("");
    setSuccess("");

    try {
      await accountPasskeyService.enroll(name);
      setName("");
      setSuccess("Your passkey was registered successfully.");
      await reload();
    } catch {
      setError(
        "Passkey registration failed or was cancelled. Please try again.",
      );
    } finally {
      setBusy(false);
    }
  }

  async function rename(passkey: PasskeySummary) {
    const normalizedName = editingName.trim();

    if (
      busy ||
      !normalizedName ||
      normalizedName.length > 100
    ) {
      return;
    }

    setBusy(true);
    setError("");
    setSuccess("");

    try {
      await accountPasskeyService.rename(passkey.id, normalizedName);

      setPasskeys((current) =>
        current.map((item) =>
          item.id === passkey.id
            ? { ...item, name: normalizedName }
            : item,
        ),
      );

      setEditingId(null);
      setEditingName("");
      setSuccess("Passkey renamed successfully.");
    } catch {
      setError("Unable to rename this passkey. Please try again.");
    } finally {
      setBusy(false);
    }
  }
  async function revoke(passkey: PasskeySummary) {
    if (busy) return;


    setBusy(true);
    setError("");
    setSuccess("");

    try {
      await accountPasskeyService.revoke(passkey.id);
      setPasskeys((current) =>
        current.filter((item) => item.id !== passkey.id),
      );
      setSuccess("Passkey revoked successfully.");
      setPendingRevocation(null);
    } catch {
      setError("Unable to revoke this passkey. Please try again.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="nf-surface space-y-5 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <Fingerprint size={23} className="text-indigo-500" />
        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Passkeys
          </h2>
          <p className="nf-text-muted text-sm">
            Register passkeys for passwordless sign-in. You can keep authenticator-app MFA enabled alongside your passkeys.
          </p>
        </div>
      </header>

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {success && (
        <p role="status" className="text-sm text-emerald-600 dark:text-emerald-400">
          {success}
        </p>
      )}

      {!supported && (
        <p className="nf-text-muted text-sm">
          This browser does not support WebAuthn passkeys.
        </p>
      )}

      {loading ? (
        <p role="status" className="nf-text-muted text-sm">
          Loading registered passkeys...
        </p>
      ) : (
        <div className="space-y-3">
          {passkeys.length === 0 ? (
            <p className="nf-text-muted text-sm">
              You have not registered any passkeys yet.
            </p>
          ) : (
            passkeys.map((passkey) => (
              <div
                key={passkey.id}
                className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-(--nf-border) p-4"
              >
                <div className="min-w-0 space-y-1">
                  <p className="nf-text-primary font-semibold">
                    {passkey.name}
                  </p>
                  {editingId === passkey.id && (
                    <div className="flex flex-wrap gap-2">
                      <input
                        aria-label="Rename passkey"
                        className="nf-input min-w-0"
                        maxLength={100}
                        value={editingName}
                        disabled={busy}
                        onChange={(event) =>
                          setEditingName(event.target.value)
                        }
                      />
                      <Button
                        disabled={busy || !editingName.trim()}
                        loading={busy}
                        onClick={() => void rename(passkey)}
                      >
                        Save name
                      </Button>
                      <Button
                        variant="outline"
                        disabled={busy}
                        onClick={() => {
                          setEditingId(null);
                          setEditingName("");
                        }}
                      >
                        Cancel
                      </Button>
                    </div>
                  )}
                  <p className="nf-text-muted text-xs">
                    Added: {formatDate(passkey.createdAt)}
                  </p>
                  <p className="nf-text-muted text-xs">
                    Last used: {formatDate(passkey.lastUsedAt)}
                  </p>
                </div>

                <Button
                  variant="outline"
                  disabled={busy}
                  onClick={() => {
                    setEditingId(passkey.id);
                    setEditingName(passkey.name);
                    setPendingRevocation(null);
                    setError("");
                    setSuccess("");
                  }}
                >
                  Rename
                </Button>

                <Button
                  variant="outline"
                  disabled={busy}
                  onClick={() => setPendingRevocation(passkey)}
                  icon={<Trash2 size={15} />}
                >
                  Revoke
                </Button>

                {pendingRevocation?.id === passkey.id && (
                  <div
                    role="alertdialog"
                    aria-modal="false"
                    aria-label="Confirm passkey revocation"
                    className="w-full rounded-xl border border-red-300 p-4 dark:border-red-800"
                  >
                    <p className="nf-text-primary text-sm font-semibold">
                      Revoke {passkey.name}?
                    </p>
                    <p className="nf-text-muted mt-1 text-sm">
                      This device will no longer be able to sign in using this passkey.
                    </p>
                    <div className="mt-3 flex flex-wrap gap-2">
                      <Button
                        disabled={busy}
                        loading={busy}
                        onClick={() => void revoke(passkey)}
                      >
                        Confirm revoke
                      </Button>
                      <Button
                        variant="outline"
                        disabled={busy}
                        onClick={() => setPendingRevocation(null)}
                      >
                        Cancel
                      </Button>
                    </div>
                  </div>
                )}
              </div>
            ))
          )}
        </div>
      )}

      <div className="space-y-3 border-t border-(--nf-border) pt-4">
        <label
          htmlFor="passkey-name"
          className="nf-text-primary block text-sm font-medium"
        >
          New passkey name
        </label>

        <input
          id="passkey-name"
          value={name}
          onChange={(event) => setName(event.target.value)}
          maxLength={100}
          placeholder="e.g. My laptop"
          disabled={busy || !supported}
          className="nf-input w-full"
        />

        <div className="flex flex-wrap gap-3">
          <Button
            disabled={busy || !supported || !name.trim()}
            loading={busy}
            onClick={() => void enroll()}
            icon={<Plus size={16} />}
          >
            Add passkey
          </Button>

          <Button
            variant="outline"
            disabled={busy || loading}
            onClick={() => void reload()}
            icon={<RefreshCw size={15} />}
          >
            Refresh
          </Button>
        </div>
      </div>
    </section>
  );
}
