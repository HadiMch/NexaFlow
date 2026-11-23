import { useState, type FormEvent } from "react";

import Button from "../ui/Button";
import {
  workspaceService,
  type AssignableWorkspaceRole,
  type WorkspaceMember,
} from "../../services/workspaceService";

interface WorkspaceMemberRoleEditorProps {
  workspaceId: string;
  member: WorkspaceMember;
  currentUserId: string;
  onUpdated: () => void;
}

export default function WorkspaceMemberRoleEditor({
  workspaceId,
  member,
  currentUserId,
  onUpdated,
}: WorkspaceMemberRoleEditorProps) {
  const [role, setRole] = useState<AssignableWorkspaceRole>(
    member.role === "Admin" ? "Admin" : "Member",
  );

  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  const canEdit =
    member.userId !== currentUserId &&
    member.role !== "Owner";

  if (!canEdit) {
    return null;
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving || role === member.role) {
      return;
    }

    setSaving(true);
    setError("");

    try {
      await workspaceService.updateMemberRole(
        workspaceId,
        member.userId,
        role,
      );

      onUpdated();
    } catch {
      setError(
        "Unable to change this member's role. Check your permissions.",
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <form
      onSubmit={(event) => void handleSubmit(event)}
      className="space-y-2"
    >
      <div className="flex flex-wrap items-center gap-2">
        <label
          htmlFor={`member-role-${member.userId}`}
          className="sr-only"
        >
          Role for {member.email}
        </label>

        <select
          id={`member-role-${member.userId}`}
          value={role}
          disabled={saving}
          onChange={(event) => {
            setRole(event.target.value as AssignableWorkspaceRole);
            setError("");
          }}
          className="nf-input nf-focusable min-h-9 rounded-lg border px-2 text-xs"
        >
          <option value="Member">Member</option>
          <option value="Admin">Admin</option>
        </select>

        <Button
          type="submit"
          size="sm"
          loading={saving}
          disabled={role === member.role}
        >
          Update role
        </Button>
      </div>

      {error && (
        <p
          role="alert"
          className="text-xs text-red-600 dark:text-red-400"
        >
          {error}
        </p>
      )}
    </form>
  );
}
