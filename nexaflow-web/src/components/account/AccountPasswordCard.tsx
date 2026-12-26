import { useState } from "react";
import { LockKeyhole } from "lucide-react";

import SecurityActionCard from "./SecurityActionCard";
import AccountPasswordForm from "./AccountPasswordForm";

export default function AccountPasswordCard() {
  const [open, setOpen] = useState(false);

  return (
    <>
      <SecurityActionCard
        title="Password"
        description="Manage the password used to sign in to your account."
        icon={<LockKeyhole size={24} />}
        actionLabel="Change password"
        onAction={() => setOpen(true)}
      >
        <p className="nf-text-muted text-xs">
          Changing your password will sign out all existing sessions.
        </p>
      </SecurityActionCard>

      {open && (
        <AccountPasswordForm onClose={() => setOpen(false)} />
      )}
    </>
  );
}
