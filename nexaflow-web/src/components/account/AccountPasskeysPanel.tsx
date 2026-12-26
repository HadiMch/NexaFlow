import Modal from "../ui/Modal";
import axios from "axios";
import { useCallback, useEffect, useRef, useState } from "react";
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

interface AccountPasskeysPanelProps {
  onCountChange?: (count: number | null) => void;
}

export default function AccountPasskeysPanel({
  onCountChange,
}: AccountPasskeysPanelProps = {}) {
  const [passkeys, setPasskeys] = useState<PasskeySummary[]>([]);
  const [name, setName] = useState("");
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editingName, setEditingName] = useState("");
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [loadError, setLoadError] = useState(false);
  const [success, setSuccess] = useState("");
  const [pendingRevocation, setPendingRevocation] = useState<PasskeySummary | null>(null);
  const requestSequence = useRef(0);

  useEffect(() => {
    onCountChange?.(
      loading || loadError ? null : passkeys.length,
    );
  }, [loading, error, passkeys.length, onCountChange, loadError]);

  const [enrollmentOpen, setEnrollmentOpen] = useState(false);

  const supported = accountPasskeyService.isSupported();

  const reload = useCallback(async () => {
    const requestId = ++requestSequence.current;

    setLoading(true);
    setError("");
    setLoadError(false);

    try {
      const items = await accountPasskeyService.list();

      if (requestId !== requestSequence.current) return;

      setPasskeys(items);
    } catch (requestError) {
      if (requestId !== requestSequence.current) return;

      if (!axios.isCancel(requestError)) {
        setLoadError(true);
        setError("Unable to load your passkeys. Please try again.");
      }
    } finally {
      if (requestId === requestSequence.current) {
        setLoading(false);
      }
    }
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void reload();
    }, 0);

    return () => {
      window.clearTimeout(timer);
      requestSequence.current += 1;
    };
  }, [reload]);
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
      ) : loadError ? null : (
        <div className="space-y-3">
          {passkeys.length === 0 ? (
            <p className="nf-text-muted text-sm">
              You have not registered any passkeys yet.
            </p>
          ) : (
            passkeys.map((passkey) => (
              <div
                key={passkey.id}
                className="nf-security-credential-row"
              >
                <div className="nf-security-row-content space-y-1">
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

                <Button className="nf-security-danger"
                  variant="outline"
                  disabled={busy}
                  onClick={() => setPendingRevocation(passkey)}
                  icon={<Trash2 size={15} />}
                >
                  Revoke
                </Button>

                {pendingRevocation?.id === passkey.id && (
                  <Modal
                    open
                    size="md"
                    title="Confirm passkey revocation"
                    disableClose={busy}
                    onClose={() => setPendingRevocation(null)}
                  >
                    <p className="nf-text-primary text-sm font-semibold">
                      Revoke {passkey.name}?
                    </p>
                    <p className="nf-text-muted mt-1 text-sm">
                      This device will no longer be able to sign in using this passkey.
                    </p>
                    <div className="mt-3 flex flex-wrap justify-end gap-3">
                      <Button
                        variant="outline"
                        disabled={busy}
                        onClick={() => setPendingRevocation(null)}
                      >
                        Cancel
                      </Button>
<Button variant="danger"
                        disabled={busy}
                        loading={busy}
                        onClick={() => void revoke(passkey)}
                      >
                        Confirm revoke
                      </Button>
                    </div>
                  </Modal>
                )}
              </div>
            ))
          )}
        </div>
      )}

      <div className="nf-security-actions border-t border-(--nf-border) pt-4">
        <Button
          disabled={busy || loading || !supported}
          onClick={() => {
            setName("");
            setError("");
            setSuccess("");
            setEnrollmentOpen(true);
          }}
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

      {enrollmentOpen && (
        <Modal
          open
          size="md"
          title="Add a passkey"
          description="Register a passkey using your device or security key."
          disableClose={busy}
          onClose={() => setEnrollmentOpen(false)}
        >
          <div className="space-y-4">
            {error && (
              <p role="alert" className="text-sm text-red-500">
                {error}
              </p>
            )}

            {success && (
              <p role="status" className="text-sm text-emerald-500">
                {success}
              </p>
            )}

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

            <p className="nf-text-muted text-sm">
              Your browser will guide you through secure passkey creation.
            </p>

            <div className="flex flex-wrap justify-end gap-3">
              <Button
                variant="outline"
                disabled={busy}
                onClick={() => setEnrollmentOpen(false)}
              >
                Cancel
              </Button>

              <Button
                disabled={busy || !supported || !name.trim()}
                loading={busy}
                onClick={() => void enroll()}
              >
                Create passkey
              </Button>
            </div>
          </div>
        </Modal>
      )}
    </section>
  );
}
