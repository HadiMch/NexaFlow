import { useId } from "react";
import { CheckCircle2, Circle, ShieldCheck } from "lucide-react";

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
  const headingId = useId();

  return (
    <section
      role="group"
      aria-labelledby={headingId}
      className="w-full space-y-3 rounded-xl border border-(--nf-border) p-4"
    >
      <div className="flex items-center gap-2">
        <ShieldCheck
          size={19}
          className="shrink-0 text-indigo-500"
          aria-hidden="true"
        />

        <h2
          id={headingId}
          className="nf-text-primary text-sm font-semibold"
        >
          Password requirements
        </h2>
      </div>

      <ul className="space-y-2.5" aria-label="Password requirements checklist">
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

        <Requirement
          met={passwordsMatch}
          text="Passwords match"
        />
      </ul>
    </section>
  );
}

interface RequirementProps {
  met: boolean;
  text: string;
}

function Requirement({ met, text }: RequirementProps) {
  return (
    <li
      aria-label={`${text}: ${met ? "met" : "not met"}`}
      className={`flex items-center gap-2.5 text-xs transition-colors ${
        met
          ? "text-emerald-600 dark:text-emerald-400"
          : "nf-text-muted"
      }`}
    >
      {met ? (
        <CheckCircle2
          size={16}
          className="shrink-0"
          aria-hidden="true"
        />
      ) : (
        <Circle
          size={16}
          className="shrink-0"
          aria-hidden="true"
        />
      )}

      <span>{text}</span>
    </li>
  );
}