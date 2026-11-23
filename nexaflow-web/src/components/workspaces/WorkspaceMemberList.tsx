import { Trash2 } from "lucide-react";

import Button from "../ui/Button";
import WorkspaceMemberRoleEditor from "./WorkspaceMemberRoleEditor";
import type { WorkspaceMember } from "../../services/workspaceService";

interface WorkspaceMemberListProps {
  workspaceId: string;
  currentUserId: string;
  isOwner: boolean;
  members: WorkspaceMember[];
  onUpdated: () => void;
  onRemove: (member: WorkspaceMember) => void;
}

export default function WorkspaceMemberList({
  workspaceId,
  currentUserId,
  isOwner,
  members,
  onUpdated,
  onRemove,
}: WorkspaceMemberListProps) {
  return (
    <ul className="space-y-2">
      {members.map((member) => (
        <li
          key={member.userId}
          className="flex flex-wrap items-center justify-between gap-3 rounded-xl border px-4 py-3"
          style={{ borderColor: "var(--nf-border)" }}
        >
          <div className="min-w-0">
            <p className="nf-text-primary break-all text-sm font-medium">
              {member.email}
            </p>

            <p className="nf-text-muted mt-1 break-all text-xs">
              User ID: {member.userId}
            </p>
          </div>

          {isOwner &&
          member.userId !== currentUserId &&
          member.role !== "Owner" ? (
            <div className="flex flex-wrap items-center gap-2">
              <WorkspaceMemberRoleEditor
                key={`${workspaceId}:${member.userId}:${member.role}`}
                workspaceId={workspaceId}
                member={member}
                currentUserId={currentUserId}
                onUpdated={onUpdated}
              />

              <Button
                type="button"
                variant="danger"
                size="sm"
                icon={<Trash2 size={14} />}
                onClick={() => onRemove(member)}
              >
                Remove
              </Button>
            </div>
          ) : (
            <span
              className="nf-text-secondary rounded-lg border px-3 py-1 text-xs font-semibold"
              style={{ borderColor: "var(--nf-border)" }}
            >
              {member.role}
            </span>
          )}
        </li>
      ))}
    </ul>
  );
}
