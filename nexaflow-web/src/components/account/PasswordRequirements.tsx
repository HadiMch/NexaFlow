import { ShieldCheck } from "lucide-react";

import {
  MIN_PASSWORD_LENGTH,
  MAX_PASSWORD_LENGTH,
  MIN_UNIQUE_CHARACTERS,
} from "../../utils/passwordValidation";

interface PasswordRequirementsProps {
  meetsLengthRequirement: boolean;
  meetsUniqueCharacterRequirement: boolean;
  passwordIsDifferent?: boolean;
  passwordsMatch: boolean;
}

export default function PasswordRequirements({
  meetsLengthRequirement,
  meetsUniqueCharacterRequirement,
  passwordIsDifferent,
  passwordsMatch,
}: PasswordRequirementsProps) {
  return (
    <div className="space-y-2 rounded-xl border border-(--nf-border) p-4">
      <div className="flex items-center gap-2">
        <ShieldCheck size={17} className="text-indigo-500" aria-hidden="true" />

        <p className="nf-text-primary text-sm font-semibold">
          Password requirements
        </p>
      </div>

      <Requirement
        met={meetsLengthRequirement}
        text={`Between ${MIN_PASSWORD_LENGTH} and ${MAX_PASSWORD_LENGTH} characters`}
      />

      <Requirement
        met={meetsUniqueCharacterRequirement}
        text={
          MIN_UNIQUE_CHARACTERS === 4
            ? "At least four distinct characters"
            : `At least ${MIN_UNIQUE_CHARACTERS} distinct characters`
        }
      />

      {passwordIsDifferent !== undefined && (
        <Requirement
          met={passwordIsDifferent}
          text="Different from your current password"
        />
      )}

      <Requirement met={passwordsMatch} text="Passwords match" />
    </div>
  );
}

interface RequirementProps {
  met: boolean;
  text: string;
}

function Requirement({ met, text }: RequirementProps) {
  return (
    <p
      className={`flex items-center gap-2 text-xs ${
        met ? "text-emerald-600 dark:text-emerald-400" : "nf-text-muted"
      }`}
    >
      <span aria-hidden="true">{met ? "✓" : "○"}</span>

      {text}
    </p>
  );
}
