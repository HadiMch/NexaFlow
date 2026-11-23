import ConfirmDialog from "../ui/ConfirmDialog";
import type { WorkspaceMember } from "../../services/workspaceService";

interface WorkspaceMemberRemovalDialogProps {
  member: WorkspaceMember | null;
  loading: boolean;
  onConfirm: () => void;
  onCancel: () => void;
}

export default function WorkspaceMemberRemovalDialog({
  member,
  loading,
  onConfirm,
  onCancel,
}: WorkspaceMemberRemovalDialogProps) {
  return (
    <ConfirmDialog
      open={member !== null}
      title="Remove Workspace Member"
      description={
        member
          ? `Are you sure you want to remove ${member.email} from this workspace?`
          : ""
      }
      confirmLabel="Remove Member"
      loading={loading}
      onConfirm={onConfirm}
      onCancel={onCancel}
    />
  );
}
