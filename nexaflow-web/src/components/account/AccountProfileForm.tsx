import { useState } from "react";
import type { FormEvent } from "react";
import { Save, UserRound } from "lucide-react";

import Input from "../ui/Input";
import Button from "../ui/Button";

import type {
  AccountProfile,
  UpdateAccountProfileRequest,
} from "../../types/account";

interface AccountProfileFormProps {
  profile: AccountProfile;
  saving: boolean;
  onSave: (request: UpdateAccountProfileRequest) => Promise<boolean>;
}

export default function AccountProfileForm({
  profile,
  saving,
  onSave,
}: AccountProfileFormProps) {
  const [firstName, setFirstName] = useState(profile.firstName ?? "");

  const [lastName, setLastName] = useState(profile.lastName ?? "");

  const hasChanges =
    firstName.trim() !== (profile.firstName ?? "") ||
    lastName.trim() !== (profile.lastName ?? "");

  const isValid =
    firstName.trim().length > 0 &&
    lastName.trim().length > 0 &&
    firstName.trim().length <= 100 &&
    lastName.trim().length <= 100;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving || !hasChanges || !isValid) return;

    const saved = await onSave({
      firstName: firstName.trim(),
      lastName: lastName.trim(),
    });

    if (saved) {
      setFirstName(firstName.trim());
      setLastName(lastName.trim());
    }
  }

  function handleReset() {
    setFirstName(profile.firstName ?? "");
    setLastName(profile.lastName ?? "");
  }

  return (
    <section className="nf-surface space-y-6 p-5 sm:p-6">
      <header className="flex items-center gap-3">
        <UserRound size={22} className="text-indigo-500" />

        <div>
          <h2 className="nf-text-primary text-lg font-semibold">
            Personal information
          </h2>

          <p className="nf-text-muted text-sm">
            Manage your personal profile details.
          </p>
        </div>
      </header>

      <form onSubmit={handleSubmit} className="space-y-5">
        <div className="grid gap-4 sm:grid-cols-2">
          <Input
            label="First name"
            name="firstName"
            autoComplete="given-name"
            value={firstName}
            onChange={(event) => setFirstName(event.target.value)}
            maxLength={100}
            disabled={saving}
            required
          />

          <Input
            label="Last name"
            name="lastName"
            autoComplete="family-name"
            value={lastName}
            onChange={(event) => setLastName(event.target.value)}
            maxLength={100}
            disabled={saving}
            required
          />
        </div>

        <Input
          label="Email address"
          type="email"
          value={profile.email}
          readOnly
          helperText="Email changes require a separate verification process."
        />

        <div className="flex flex-wrap justify-end gap-3">
          <Button
            variant="outline"
            disabled={saving || !hasChanges}
            onClick={handleReset}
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
    </section>
  );
}
