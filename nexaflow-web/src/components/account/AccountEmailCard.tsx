import { useEffect, useState } from "react";
import { Check, Copy, Mail } from "lucide-react";

import Button from "../ui/Button";
import AccountEmailChangeForm from "./AccountEmailChangeForm";

interface AccountEmailCardProps {
  email: string;
  emailConfirmed: boolean;
  integrated?: boolean;
}

export default function AccountEmailCard({
  email,
  emailConfirmed,
  integrated = false,
}: AccountEmailCardProps) {
  const [open, setOpen] = useState(false);
  const [copied, setCopied] = useState(false);
  const [copyError, setCopyError] = useState("");

  useEffect(() => {
    if (!copied) return;

    const timeout = window.setTimeout(() => {
      setCopied(false);
    }, 2500);

    return () => window.clearTimeout(timeout);
  }, [copied]);

  async function copyEmail() {
    setCopyError("");

    try {
      await navigator.clipboard.writeText(email);
      setCopied(true);
    } catch {
      setCopied(false);
      setCopyError("Unable to copy the email address. Please copy it manually.");
    }
  }

  return (
    <section className={integrated ? "space-y-4" : "nf-surface space-y-5 p-5 sm:p-6"}>
      <header className="flex items-center gap-3">
        <Mail size={22} className="text-indigo-500" aria-hidden="true" />

        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Email address
          </h2>
          <p className="nf-text-muted text-sm">
            Manage your sign-in email address.
          </p>
        </div>
      </header>

      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="min-w-0 space-y-2">
          <p className="nf-text-muted text-xs">
            Current email address
          </p>

          <div className="flex flex-wrap items-center gap-2">
            <span className="nf-text-primary break-all text-sm font-medium">
              {email}
            </span>

            <Button
              type="button"
              variant="ghost"
              size="sm"
              icon={copied ? <Check size={16} /> : <Copy size={16} />}
              onClick={() => void copyEmail()}
            >
              {copied ? "Copied" : "Copy email"}
            </Button>
          </div>

          <p className={`text-xs font-medium ${
            emailConfirmed
              ? "text-emerald-600 dark:text-emerald-400"
              : "text-amber-600 dark:text-amber-400"
          }`}>
            {emailConfirmed ? "Verified email" : "Unverified email"}
          </p>
        </div>

        <Button
          type="button"
          variant="outline"
          onClick={() => setOpen(true)}
        >
          Change email
        </Button>
      </div>

      <div role="status" className="sr-only">
        {copied ? "Email address copied." : ""}
      </div>

      {copyError && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {copyError}
        </p>
      )}

      {open && (
        <AccountEmailChangeForm
          currentEmail={email}
          onClose={() => setOpen(false)}
        />
      )}
    </section>
  );
}
