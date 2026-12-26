import { useState, type FormEvent } from "react";

import Button from "../ui/Button";
import Input from "../ui/Input";

interface Props {
  workspaceName: string;
  submitting: boolean;
  onAccept: (password: string) => Promise<boolean>;
  onDecline: () => Promise<boolean>;
}

export default function WorkspaceOwnershipTransferResponseForm({
  workspaceName,
  submitting,
  onAccept,
  onDecline,
}: Props) {
  const [password, setPassword] = useState("");
  const [confirmed, setConfirmed] = useState(false);

  const valid =
    confirmed &&
    password.length > 0 &&
    password.length <= 256;

  async function accept(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!valid || submitting) return;

    const confirmation = password;

    setPassword("");
    setConfirmed(false);

    await onAccept(confirmation);
  }

  async function decline() {
    if (submitting) return;

    setPassword("");
    setConfirmed(false);

    await onDecline();
  }

  return (
    <form
      className="space-y-3"
      onSubmit={(event) => void accept(event)}
    >
      <p className="nf-text-primary text-sm font-semibold">
        You have been offered ownership of {workspaceName}.
      </p>

      <p className="nf-text-secondary text-sm">
        Accepting grants you full workspace ownership and
        changes the previous owner's role to administrator.
      </p>

      <label className="nf-text-secondary flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          checked={confirmed}
          disabled={submitting}
          onChange={(event) => setConfirmed(event.target.checked)}
        />

        I understand and accept the ownership responsibilities.
      </label>

      <Input
        label="Confirm your current password"
        type="password"
        autoComplete="current-password"
        value={password}
        maxLength={256}
        disabled={submitting}
        onChange={(event) => setPassword(event.target.value)}
        required
      />

      <div className="flex flex-wrap gap-2">
        <Button
          type="submit"
          loading={submitting}
          disabled={!valid}
        >
          Accept ownership
        </Button>

        <Button
          type="button"
          variant="outline"
          disabled={submitting}
          onClick={() => void decline()}
        >
          Decline transfer
        </Button>
      </div>
    </form>
  );
}
