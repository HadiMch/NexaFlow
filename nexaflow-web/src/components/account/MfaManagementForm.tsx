import { useState, type FormEvent } from "react";

import type { MfaManagementRequest } from "../../services/mfaTypes";
import { normalizeMfaCode } from "../../utils/mfaValidation";
import Input from "../ui/Input";
import Button from "../ui/Button";

export type MfaManagementAction = "disable" | "regenerate";

interface MfaManagementFormProps {
  action: MfaManagementAction;
  busy: boolean;
  onSubmit: (request: MfaManagementRequest) => Promise<void>;
  onCancel: () => void;
}

export default function MfaManagementForm({
  action,
  busy,
  onSubmit,
  onCancel,
}: MfaManagementFormProps) {
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [useRecoveryCode, setUseRecoveryCode] = useState(false);

  const normalized = normalizeMfaCode(code, useRecoveryCode);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (busy || !password || !normalized) return;

    const request = {
      password,
      code: normalized,
      useRecoveryCode,
    };

    setPassword("");
    setCode("");

    await onSubmit(request);
  }

  return (
    <form onSubmit={submit} className="space-y-4">
      <p className="rounded-xl border border-amber-500/30 bg-amber-500/10 p-4 text-sm">
        {action === "disable"
          ? "Disabling MFA removes an important layer of account protection."
          : "Regenerating recovery codes invalidates every previous recovery code."}
        {" "}All existing sessions will be signed out.
      </p>

      <Input
        label="Current password"
        name="mfaManagementPassword"
        type="password"
        autoComplete="current-password"
        maxLength={256}
        value={password}
        onChange={(event) => setPassword(event.target.value)}
        disabled={busy}
        required
      />

      <Input
        label={useRecoveryCode ? "Recovery code" : "Authenticator code"}
        name="mfaManagementCode"
        type="text"
        autoComplete={useRecoveryCode ? "off" : "one-time-code"}
        inputMode={useRecoveryCode ? "text" : "numeric"}
        maxLength={useRecoveryCode ? 64 : 6}
        value={code}
        onChange={(event) => setCode(event.target.value)}
        disabled={busy}
        required
      />

      <label className="flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          checked={useRecoveryCode}
          disabled={busy}
          onChange={(event) => {
            setCode("");
            setUseRecoveryCode(event.target.checked);
          }}
        />
        Use a recovery code
      </label>

      <div className="flex flex-wrap justify-end gap-3">
        <Button
          type="button"
          variant="outline"
          disabled={busy}
          onClick={onCancel}
        >
          Cancel
        </Button>

        <Button
          type="submit"
          loading={busy}
          disabled={!password || !normalized}
        >
          {action === "disable"
            ? "Disable MFA"
            : "Generate new recovery codes"}
        </Button>
      </div>
    </form>
  );
}
