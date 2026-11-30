import { useState, type FormEvent } from "react";
import { UserPlus } from "lucide-react";

import Button from "../ui/Button";
import Input from "../ui/Input";
import { workspaceService } from "../../services/workspaceService";

interface Props {
  workspaceId: string;
  onAdded: () => void;
}

export default function WorkspaceMemberEmailAddForm({
  workspaceId,
  onAdded,
}: Props) {
  const [email, setEmail] = useState("");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const normalizedEmail = email.trim();

    if (saving || !normalizedEmail) return;

    setSaving(true);
    setError("");
    setSuccess("");

    try {
      await workspaceService.addMemberByEmail(
        workspaceId,
        normalizedEmail,
      );

      setEmail("");
      setSuccess("Member added successfully.");
      onAdded();
    } catch {
      setError(
        "Unable to add this member. Check the email address and your permissions.",
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <form
      onSubmit={(event) => void handleSubmit(event)}
      className="space-y-3 rounded-xl border p-4"
      style={{ borderColor: "var(--nf-border)" }}
    >
      <div className="flex items-center gap-2">
        <UserPlus size={17} aria-hidden="true" />

        <h5 className="nf-text-primary text-sm font-semibold">
          Add Member by Email
        </h5>
      </div>

      <p className="nf-text-muted text-xs">
        Enter the email address of an existing, verified NexaFlow account.
        New members receive the Member role.
      </p>

      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <div className="min-w-0 flex-1">
          <Input
            label="Member email"
            type="email"
            value={email}
            maxLength={256}
            required
            disabled={saving}
            autoComplete="off"
            placeholder="member@example.com"
            onChange={(event) => {
              setEmail(event.target.value);
              setError("");
              setSuccess("");
            }}
          />
        </div>

        <Button
          type="submit"
          size="sm"
          loading={saving}
          disabled={saving || !email.trim()}
        >
          Add by Email
        </Button>
      </div>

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
    </form>
  );
}
