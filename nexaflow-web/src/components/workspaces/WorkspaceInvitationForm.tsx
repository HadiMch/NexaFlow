import axios from "axios";
import { useRef, useState, type FormEvent } from "react";
import { MailPlus } from "lucide-react";

import Button from "../ui/Button";
import Input from "../ui/Input";
import {
  workspaceInvitationService,
} from "../../services/workspaceInvitationService";

interface Props {
  workspaceId: string;
  onRequested: () => void;
}

export default function WorkspaceInvitationForm({
  workspaceId,
  onRequested,
}: Props) {
  const [email, setEmail] = useState("");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const submitting = useRef(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const recipient = email.trim();

    if (
      submitting.current ||
      !recipient ||
      recipient.length > 254
    ) {
      return;
    }

    submitting.current = true;
    setSaving(true);
    setError("");
    setSuccess("");

    try {
      await workspaceInvitationService.issue(
        workspaceId,
        recipient,
      );

      setEmail("");
      setSuccess(
        `Invitation request submitted for ${recipient}. The invitation will be sent by email if eligible. Ask the recipient to check their inbox or spam folder.`,
      );
      onRequested();
    } catch (error: unknown) {
      const status = axios.isAxiosError(error)
        ? error.response?.status
        : undefined;

      switch (status) {
        case 503:
          setError("Workspace invitations are temporarily unavailable.");
          break;
        case 403:
          setError("You do not have permission to invite workspace members.");
          break;
        case 429:
          setError("Too many invitation requests. Please try again later.");
          break;
        case 409:
          setError("The invitation request conflicted with another change. Please retry.");
          break;
        default:
          setError("Unable to request an invitation. Please try again.");
      }
    } finally {
      submitting.current = false;
      setSaving(false);
    }
  }

  return (
    <form
      aria-label="Invite workspace member"
      onSubmit={(event) => void handleSubmit(event)}
      className="workspace-invitation-form space-y-3 rounded-xl border p-4"
      style={{ borderColor: "var(--nf-border)" }}
    >
      <div className="flex items-center gap-2">
        <MailPlus size={17} aria-hidden="true" />

        <h5 className="nf-text-primary text-sm font-semibold">
          Invite Member
        </h5>
      </div>

      <p className="nf-text-muted text-xs">
        Recipients must accept their invitation using a verified
        NexaFlow account with the matching email address.
        New members receive the Member role.
      </p>

      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <div className="min-w-0 flex-1">
          <Input
            label="Recipient email"
            type="email"
            value={email}
            maxLength={254}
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
          Send Invitation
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
