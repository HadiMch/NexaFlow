import { useId, useState, type FormEvent } from "react";

import Button from "../ui/Button";
import Input from "../ui/Input";

import type { WorkspaceMember } from "../../services/workspaceService";

interface Props {
  recipients: WorkspaceMember[];
  submitting: boolean;
  onSubmit: (
    recipientUserId: string,
    password: string,
  ) => Promise<boolean>;
}

export default function WorkspaceOwnershipTransferForm({
  recipients,
  submitting,
  onSubmit,
}: Props) {
  const selectId = useId();
  const [recipientId, setRecipientId] = useState("");
  const [password, setPassword] = useState("");

  const eligible = recipients.some(
    (member) => member.userId === recipientId,
  );

  const valid =
    eligible &&
    password.length > 0 &&
    password.length <= 256;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!valid || submitting) return;

    const confirmation = password;
    setPassword("");

    await onSubmit(recipientId, confirmation);
  }

  if (recipients.length === 0) {
    return (
      <p className="nf-text-muted text-sm">
        No eligible ownership recipients are available.
      </p>
    );
  }

  return (
    <form
      className="space-y-3"
      onSubmit={(event) => void handleSubmit(event)}
    >
      <p className="nf-text-secondary text-sm">
        The recipient must accept within 24 hours.
        After acceptance, you will become an administrator.
      </p>

      <label
        htmlFor={selectId}
        className="nf-text-secondary block text-sm font-semibold"
      >
        New workspace owner
      </label>

      <select
        id={selectId}
        className="nf-input w-full rounded-xl border p-3 text-sm"
        value={recipientId}
        disabled={submitting}
        onChange={(event) => {
          setRecipientId(event.target.value);
          setPassword("");
        }}
        required
      >
        <option value="">Select a member</option>

        {recipients.map((member) => (
          <option key={member.userId} value={member.userId}>
            {member.email} ({member.role})
          </option>
        ))}
      </select>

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

      <Button
        type="submit"
        variant="danger"
        loading={submitting}
        disabled={!valid}
      >
        Request ownership transfer
      </Button>
    </form>
  );
}
