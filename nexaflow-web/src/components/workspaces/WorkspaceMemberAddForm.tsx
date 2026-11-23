import { useState, type FormEvent } from "react";
import { UserPlus } from "lucide-react";

import Button from "../ui/Button";
import Input from "../ui/Input";
import { workspaceService } from "../../services/workspaceService";

interface WorkspaceMemberAddFormProps {
  workspaceId: string;
  currentUserId: string;
  onAdded: () => void;
}

export default function WorkspaceMemberAddForm({
  workspaceId,
  currentUserId,
  onAdded,
}: WorkspaceMemberAddFormProps) {
  const [userId, setUserId] = useState("");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const normalizedId = userId.trim();

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving) return;

    if (!normalizedId) {
      setError("User ID is required.");
      return;
    }

    if (normalizedId === currentUserId) {
      setError("You cannot add yourself.");
      return;
    }

    setSaving(true);
    setError("");
    setSuccess("");

    try {
      await workspaceService.addMember(workspaceId, normalizedId);

      setUserId("");
      setSuccess("Member added successfully.");
      onAdded();
    } catch {
      setError(
        "Unable to add this member. Verify the user ID and your permissions.",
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
        <UserPlus size={17} className="nf-text-muted" aria-hidden="true" />

        <h5 className="nf-text-primary text-sm font-semibold">
          Add Workspace Member
        </h5>
      </div>

      <p className="nf-text-muted text-xs">
        Enter the User ID of an existing NexaFlow account.
        New members receive the Member role by default.
      </p>

      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <div className="min-w-0 flex-1">
          <Input
            label="User ID"
            value={userId}
            onChange={(event) => {
              setUserId(event.target.value);
              setError("");
              setSuccess("");
            }}
            placeholder="Existing account User ID"
            autoComplete="off"
            disabled={saving}
            required
          />
        </div>

        <Button
          type="submit"
          size="sm"
          loading={saving}
          disabled={!normalizedId || normalizedId === currentUserId}
          icon={<UserPlus size={15} />}
        >
          Add Member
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
