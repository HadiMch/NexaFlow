import Button from "../ui/Button";
import WorkspaceOwnershipTransferForm from "./WorkspaceOwnershipTransferForm";
import useWorkspaceMembers from "./useWorkspaceMembers";

import {
  getEligibleOwnershipRecipients,
} from "../../utils/workspaceOwnershipTransferPermissions";

interface Props {
  workspaceId: string;
  currentUserId: string;
  submitting: boolean;
  onSubmit: (
    recipientUserId: string,
    password: string,
  ) => Promise<boolean>;
}

export default function WorkspaceOwnershipTransferOwnerForm({
  workspaceId,
  currentUserId,
  submitting,
  onSubmit,
}: Props) {
  const { members, loading, error, refresh } =
    useWorkspaceMembers(workspaceId);

  if (loading) {
    return <p role="status">Loading eligible members...</p>;
  }

  if (error) {
    return (
      <div className="space-y-2">
        <p role="alert">Unable to load eligible members.</p>

        <Button variant="outline" size="sm" onClick={refresh}>
          Retry loading members
        </Button>
      </div>
    );
  }

  const recipients = getEligibleOwnershipRecipients(
    members,
    currentUserId,
    "Owner",
  );

  return (
    <WorkspaceOwnershipTransferForm
      recipients={recipients}
      submitting={submitting}
      onSubmit={onSubmit}
    />
  );
}
