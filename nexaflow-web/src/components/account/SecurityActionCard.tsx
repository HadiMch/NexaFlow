import type { ReactNode } from "react";
import Button from "../ui/Button";

interface SecurityActionCardProps {
  title: string;
  description: string;
  icon: ReactNode;
  actionLabel: string;
  onAction: () => void;
  disabled?: boolean;
  children?: ReactNode;
}

export default function SecurityActionCard({
  title,
  description,
  icon,
  actionLabel,
  onAction,
  disabled = false,
  children,
}: SecurityActionCardProps) {
  return (
    <section className="nf-surface space-y-4 p-5 sm:p-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center">
        <div className="flex min-w-0 flex-1 items-start gap-3">
          <div
            aria-hidden="true"
            className="shrink-0 rounded-xl bg-indigo-500/10 p-3 text-indigo-500"
          >
            {icon}
          </div>

          <div className="min-w-0 space-y-1">
            <h2 className="nf-text-primary text-lg font-semibold">
              {title}
            </h2>
            <p className="nf-text-muted text-sm">
              {description}
            </p>
          </div>
        </div>

        <Button
          type="button"
          variant="outline"
          disabled={disabled}
          onClick={onAction}
        >
          {actionLabel}
        </Button>
      </div>

      {children}
    </section>
  );
}
