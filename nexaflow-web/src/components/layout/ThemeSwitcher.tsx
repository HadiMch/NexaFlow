import { useEffect, useId, useRef, useState } from "react";
import { Check, Monitor, Moon, Sun } from "lucide-react";

import { useTheme } from "../../hooks/useTheme";
import type { ThemePreference } from "../../context/ThemeContext";

const options: {
  value: ThemePreference;
  label: string;
  icon: typeof Sun;
}[] = [
  { value: "light", label: "Light", icon: Sun },
  { value: "dark", label: "Dark", icon: Moon },
  { value: "system", label: "System", icon: Monitor },
];

export default function ThemeSwitcher() {
  const { theme, setTheme } = useTheme();

  const [open, setOpen] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const panelId = useId();

  const current = options.find(
    (option) => option.value === theme,
  ) ?? options[2];

  const CurrentIcon = current.icon;

  useEffect(() => {
    if (!open) return;

    function handlePointer(event: PointerEvent) {
      if (
        event.target instanceof Node &&
        !rootRef.current?.contains(event.target)
      ) {
        setOpen(false);
      }
    }

    function handleKey(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setOpen(false);
        triggerRef.current?.focus();
      }
    }

    document.addEventListener("pointerdown", handlePointer);
    document.addEventListener("keydown", handleKey);

    return () => {
      document.removeEventListener("pointerdown", handlePointer);
      document.removeEventListener("keydown", handleKey);
    };
  }, [open]);

  return (
    <div
      ref={rootRef}
      className="nf-topbar-theme-control"
      onBlur={(event) => {
        if (
          event.relatedTarget instanceof Node &&
          !event.currentTarget.contains(event.relatedTarget)
        ) {
          setOpen(false);
        }
      }}
    >
      <button
        ref={triggerRef}
        type="button"
        className="nf-topbar-icon nf-focusable"
        aria-label={`Appearance: ${current.label}`}
        title={`Appearance: ${current.label}`}
        aria-expanded={open}
        aria-controls={panelId}
        onClick={() => setOpen((value) => !value)}
      >
        <CurrentIcon
          size={20}
          strokeWidth={1.8}
          aria-hidden="true"
        />
      </button>

      {open && (
        <div
          id={panelId}
          className="nf-topbar-dropdown nf-topbar-theme-dropdown"
          role="group"
          aria-label="Appearance"
        >
          <p className="nf-topbar-dropdown-heading">
            Appearance
          </p>

          {options.map(({ value, label, icon: Icon }) => (
            <button
              key={value}
              type="button"
              aria-pressed={theme === value}
              aria-label={`${label} theme`}
              className="nf-topbar-dropdown-item nf-focusable"
              onClick={() => {
                setTheme(value);
                setOpen(false);
                triggerRef.current?.focus();
              }}
            >
              <Icon size={18} aria-hidden="true" />

              <span className="flex-1">{label}</span>

              {theme === value && (
                <Check
                  size={16}
                  className="nf-topbar-selection-check"
                  aria-hidden="true"
                />
              )}
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
