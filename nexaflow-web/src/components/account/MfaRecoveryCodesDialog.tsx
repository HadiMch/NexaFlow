import { useEffect, useRef, useState } from "react";
import { ShieldCheck, Download } from "lucide-react";

interface MfaRecoveryCodesDialogProps {
  codes: readonly string[];
  onFinish: () => void;
}

export default function MfaRecoveryCodesDialog({
  codes,
  onFinish,
}: MfaRecoveryCodesDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const [acknowledged, setAcknowledged] = useState(false);

  useEffect(() => {
    const dialog = dialogRef.current;

    dialog?.showModal();

    return () => dialog?.close();
  }, []);

  function downloadCodes() {
    const content = [
      "NexaFlow recovery codes",
      "",
      "Each code can be used only once.",
      "Store these codes securely and separately from your password.",
      "",
      ...codes,
    ].join("\n");

    const url = URL.createObjectURL(
      new Blob([content], { type: "text/plain" }),
    );

    try {
      const link = document.createElement("a");

      link.href = url;
      link.download = "nexaflow-recovery-codes.txt";
      link.click();
    } finally {
      window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
  }

  return (
    <dialog
      ref={dialogRef}
      aria-labelledby="mfa-recovery-title"
      onCancel={(event) => event.preventDefault()}
      className="nf-surface nf-text-primary m-auto max-h-[90vh] w-full max-w-xl overflow-y-auto rounded-2xl p-6 backdrop:bg-black/60"
    >
      <div className="space-y-5">
        <ShieldCheck size={30} className="text-indigo-500" />

        <h2 id="mfa-recovery-title" className="text-xl font-bold">
          Save your recovery codes
        </h2>

        <p className="nf-text-secondary text-sm">
          These codes are shown only once. Each code can be used
          once if you lose access to your authenticator.
        </p>

        <div className="space-y-2 rounded-xl border p-4">
          {codes.map((code) => (
            <p
              key={code}
              className="break-all font-mono text-sm"
            >
              {code}
            </p>
          ))}
        </div>

        <button
          type="button"
          onClick={downloadCodes}
          className="nf-button-primary flex items-center gap-2 rounded-xl px-4 py-3"
        >
          <Download size={17} />
          Download recovery codes
        </button>

        <p className="nf-text-muted text-xs">
          Downloads are unencrypted. Move the file into secure storage.
          Never share these codes.
        </p>

        <label className="flex items-start gap-3 text-sm">
          <input
            type="checkbox"
            checked={acknowledged}
            onChange={(event) =>
              setAcknowledged(event.target.checked)
            }
          />
          I have securely saved my recovery codes.
        </label>

        <button
          type="button"
          disabled={!acknowledged}
          onClick={onFinish}
          className="nf-button-primary w-full rounded-xl px-4 py-3 disabled:opacity-50"
        >
          Continue to sign in
        </button>
      </div>
    </dialog>
  );
}
