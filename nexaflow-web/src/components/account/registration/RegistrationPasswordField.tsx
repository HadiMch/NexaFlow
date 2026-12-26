import { useId, useState } from "react";
import { Eye, EyeOff, LockKeyhole } from "lucide-react";

interface RegistrationPasswordFieldProps {
  label: string;
  name: string;
  value: string;
  disabled: boolean;
  onChange: (value: string) => void;
}

export default function RegistrationPasswordField({
  label,
  name,
  value,
  disabled,
  onChange,
}: RegistrationPasswordFieldProps) {
  const id = useId();
  const [visible, setVisible] = useState(false);

  return (
    <div className="min-w-0 space-y-1.5">
      <label
        htmlFor={id}
        className="nf-auth-field-label"
      >
        {label}
        <span
          className="ml-1"
          style={{ color: "var(--nf-danger)" }}
        >
          *
        </span>
      </label>

      <div className="relative">
        <span className="nf-text-muted pointer-events-none absolute inset-y-0 left-3.5 flex items-center">
          <LockKeyhole size={17} strokeWidth={1.7} aria-hidden="true" />
        </span>
        <input
          id={id}
          name={name}
          type={visible ? "text" : "password"}
          autoComplete="new-password"
          value={value}
          required
          minLength={14}
          maxLength={128}
          disabled={disabled}
          onChange={(event) => onChange(event.target.value)}
          className="nf-input nf-auth-field w-full rounded-xl border py-2.5 pl-10 pr-12 text-sm"
        />

        <button
          type="button"
          disabled={disabled}
          aria-label={`${visible ? "Hide" : "Show"} ${label.toLowerCase()}`}
          aria-pressed={visible}
          onClick={() => setVisible((current) => !current)}
          className="nf-focusable nf-auth-password-toggle nf-text-muted absolute inset-y-1 right-1 flex items-center"
        >
          {visible ? (
            <EyeOff size={18} aria-hidden="true" />
          ) : (
            <Eye size={18} aria-hidden="true" />
          )}
        </button>
      </div>
    </div>
  );
}
