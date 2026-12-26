import { Trash2 } from "lucide-react";

import Button from "../ui/Button";
import WorkspaceMemberRoleEditor from "./WorkspaceMemberRoleEditor";
import type { WorkspaceMember } from "../../services/workspaceService";

interface WorkspaceMemberListProps {
  workspaceId: string;
  currentUserId: string;
  isOwner: boolean;
  isAdmin?: boolean;
  members: WorkspaceMember[];
  onUpdated: () => void;
  onRemove: (member: WorkspaceMember) => void;
}

export default function WorkspaceMemberList({
  workspaceId,
  currentUserId,
  isOwner,
  isAdmin = false,
  members,
  onUpdated,
  onRemove,
}: WorkspaceMemberListProps) {
  return (
    <ul className="workspace-member-list">
  {members.map((member) => {
    const localPart = member.email.split("@")[0] ?? "";

    const initials =
      localPart
        .split(/[._+-]+/)
        .filter(Boolean)
        .slice(0, 2)
        .map((part) => part.charAt(0))
        .join("")
        .toUpperCase() || "M";

    const avatarTone = [...member.userId].reduce((hash, character) => (hash * 31 + character.charCodeAt(0)) >>> 0, 7) % 6;
    const joinedAt = member.joinedAt
      ? new Date(member.joinedAt)
      : null;

    const joinedLabel =
      joinedAt && Number.isFinite(joinedAt.getTime())
        ? joinedAt.toLocaleDateString()
        : null;

    const isCurrentUser = member.userId === currentUserId;

    return (
      <li
        key={member.userId}
        className="workspace-member-list__item"
      >
        <div className="workspace-member-list__identity">
          <div
            className={`workspace-member-list__avatar workspace-member-list__avatar--tone-${avatarTone}`}
            aria-hidden="true"
          >
            {initials}
          </div>

          <div className="workspace-member-list__details">
            <p className="workspace-member-list__email">
              {member.email}
            </p>

            <div className="workspace-member-list__meta">
              <span
                className={`workspace-member-list__role workspace-member-list__role--${member.role.toLowerCase()}`}
              >
                {member.role}
              </span>

              {isCurrentUser && (
                <span className="workspace-member-list__you">
                  You
                </span>
              )}

              {joinedLabel && (
                <span className="workspace-member-list__joined">
                  Joined {joinedLabel}
                </span>
              )}
            </div>

          </div>
        </div>

        {(isOwner || (isAdmin && member.role === "Member")) &&
        member.userId !== currentUserId &&
        member.role !== "Owner" ? (
          <div className="workspace-member-list__actions">
            {isOwner && (<WorkspaceMemberRoleEditor
              key={`${workspaceId}:${member.userId}:${member.role}`}
              workspaceId={workspaceId}
              member={member}
              currentUserId={currentUserId}
              onUpdated={onUpdated}
            />)}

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
        ) : null}
      </li>
    );
  })}
</ul>
  );
}
