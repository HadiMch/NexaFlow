import { useEffect, useState } from "react";
import { RefreshCw, UsersRound } from "lucide-react";

import Button from "../ui/Button";
import WorkspaceMemberAddForm from "./WorkspaceMemberAddForm";
import WorkspaceMemberRoleEditor from "./WorkspaceMemberRoleEditor";
import {
  workspaceService,
  type WorkspaceMember,
} from "../../services/workspaceService";

interface WorkspaceMembersPanelProps {
  workspaceId: string;
  currentUserId: string;
  isOwner: boolean;
}

export default function WorkspaceMembersPanel({
  workspaceId,
  currentUserId,
  isOwner,
}: WorkspaceMembersPanelProps) {
  const [members, setMembers] = useState<WorkspaceMember[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    let active = true;

    workspaceService.getMembers(workspaceId)
      .then((result) => {
        if (!active) return;

        setMembers(result);
        setError("");
      })
      .catch(() => {
        if (!active) return;

        setMembers([]);
        setError("Unable to load workspace members.");
      })
      .finally(() => {
        if (active) {
          setLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, [workspaceId, revision]);

  function refresh() {
    setLoading(true);
    setError("");
    setRevision((previous) => previous + 1);
  }

  return (
    <section
      aria-label="Workspace members"
      className="mt-4 space-y-4 border-t pt-4"
      style={{ borderColor: "var(--nf-border)" }}
    >
      <div className="flex items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <UsersRound
            size={18}
            aria-hidden="true"
            className="nf-text-muted"
          />

          <h4 className="nf-text-primary text-sm font-semibold">
            Members
          </h4>
        </div>

        <Button
          variant="outline"
          size="sm"
          disabled={loading}
          icon={<RefreshCw size={14} />}
          onClick={refresh}
        >
          Refresh members
        </Button>
      </div>

      {isOwner && (
        <WorkspaceMemberAddForm
          key={workspaceId}
          workspaceId={workspaceId}
          currentUserId={currentUserId}
          onAdded={refresh}
        />
      )}

      {loading ? (
        <p role="status" className="nf-text-muted text-sm">
          Loading members...
        </p>
      ) : error ? (
        <p
          role="alert"
          className="text-sm text-red-600 dark:text-red-400"
        >
          {error}
        </p>
      ) : members.length === 0 ? (
        <p className="nf-text-muted text-sm">
          No members were returned for this workspace.
        </p>
      ) : (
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
                <WorkspaceMemberRoleEditor
                  key={`${workspaceId}:${member.userId}:${member.role}`}
                  workspaceId={workspaceId}
                  member={member}
                  currentUserId={currentUserId}
                  onUpdated={refresh}
                />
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
      )}
    </section>
  );
}
