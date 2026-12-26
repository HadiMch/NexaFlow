import { useEffect, useState } from "react";
import type { FormEvent, ReactNode } from "react";
import { Save, UserRound } from "lucide-react";

import Input from "../ui/Input";
import Button from "../ui/Button";
import { getAccountNameError } from "../../utils/accountNameValidation";

import type {
  AccountProfile,
  UpdateAccountProfileRequest,
} from "../../types/account";

interface AccountProfileFormProps {
  profile: AccountProfile;
  saving: boolean;
  onDirtyChange?: (dirty: boolean) => void;
  onSave: (request: UpdateAccountProfileRequest) => Promise<boolean>;
  children?: ReactNode;
}

export default function AccountProfileForm({
  profile,
  saving,
  onSave,
  onDirtyChange,
  children,
}: AccountProfileFormProps) {
  const savedName = profile.displayName ?? "";
  const [displayName, setDisplayName] = useState(savedName);

  const hasChanges = displayName.trim() !== savedName;
  const displayNameError = getAccountNameError(
    displayName,
    "Display name",
  );

  const isValid = !displayNameError;

  useEffect(() => {
    onDirtyChange?.(hasChanges);
  }, [hasChanges, onDirtyChange]);

  useEffect(() => {
    return () => onDirtyChange?.(false);
  }, [onDirtyChange]);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving || !hasChanges || !isValid) return;

    const name = displayName.trim();

    if (await onSave({ displayName: name })) {
      setDisplayName(name);
    }
  }

  return (
    <section className="nf-surface nf-account-personal-card space-y-6 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <UserRound
          size={22}
          className="text-indigo-500"
          aria-hidden="true"
        />

        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Personal information
          </h2>

          <p className="nf-text-muted text-sm">
            Manage your identity and sign-in details.
          </p>
        </div>
      </header>

      <form
        onSubmit={handleSubmit}
        aria-label="Personal information"
        aria-busy={saving}
        className="space-y-5"
      >
        <Input
          label="Display name"
          name="displayName"
          autoComplete="nickname"
          value={displayName}
          error={hasChanges ? displayNameError : undefined}
          onChange={(event) => setDisplayName(event.target.value)}
          maxLength={100}
          disabled={saving}
          required
          helperText="The name shown across NexaFlow."
        />

        {hasChanges && (
          <p role="status" className="text-sm text-amber-600 dark:text-amber-400">
            You have unsaved changes.
          </p>
        )}

        <div className="flex flex-col-reverse gap-3 sm:flex-row sm:justify-end">
          <Button
            type="button"
            variant="outline"
            disabled={saving || !hasChanges}
            onClick={() => setDisplayName(savedName)}
          >
            Reset
          </Button>

          <Button
            type="submit"
            loading={saving}
            disabled={!hasChanges || !isValid}
            icon={<Save size={16} />}
          >
            Save changes
          </Button>
        </div>
      </form>

      {children}
    </section>
  );
}
