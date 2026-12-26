import { CheckCircle2, Circle } from "lucide-react";

interface RegistrationPasswordRequirementsProps {
  validLength: boolean;
  validDistinctCharacters: boolean;
  passwordsMatch: boolean;
}

export default function RegistrationPasswordRequirements({
  validLength,
  validDistinctCharacters,
  passwordsMatch,
}: RegistrationPasswordRequirementsProps) {
  const requirements = [
    {
      text: "14–128 characters",
      met: validLength,
    },
    {
      text: "4 distinct characters",
      met: validDistinctCharacters,
    },
    {
      text: "Passwords match",
      met: passwordsMatch,
    },
  ];

  return (
    <ul
      aria-label="Password requirements"
      className="nf-registration-password-requirements"
    >
      {requirements.map(({ text, met }) => (
        <li
          key={text}
          aria-label={`${text}: ${met ? "met" : "not met"}`}
          className={`flex items-center gap-1.5 ${
            met
              ? "text-emerald-600 dark:text-emerald-400"
              : "nf-text-muted"
          }`}
        >
          {met ? (
            <CheckCircle2
              size={14}
              className="shrink-0"
              aria-hidden="true"
            />
          ) : (
            <Circle
              size={14}
              className="shrink-0"
              aria-hidden="true"
            />
          )}

          <span>{text}</span>
        </li>
      ))}
    </ul>
  );
}
