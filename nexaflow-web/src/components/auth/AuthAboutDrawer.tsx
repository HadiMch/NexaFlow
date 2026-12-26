import { useRef } from "react";
import {
  Boxes,
  ChartNoAxesCombined,
  Info,
  ShieldCheck,
  Users,
  X,
} from "lucide-react";
import AuthBrand from "./AuthBrand";

const features = [
  {
    icon: Boxes,
    title: "Business operations",
    description: "Manage your inventory, customers and business tasks.",
  },
  {
    icon: ChartNoAxesCombined,
    title: "Analytics and insights",
    description: "Understand your business through meaningful data.",
  },
  {
    icon: Users,
    title: "Workspace collaboration",
    description: "Organize teams and collaborate across workspaces.",
  },
  {
    icon: ShieldCheck,
    title: "Account security",
    description: "Manage account access, authentication and sessions.",
  },
];

export default function AuthAboutDrawer() {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const closeButtonRef = useRef<HTMLButtonElement>(null);

  function openDrawer() {
    const dialog = dialogRef.current;

    if (dialog && !dialog.open) {
      dialog.showModal();
      closeButtonRef.current?.focus();
    }
  }

  function closeDrawer() {
    const dialog = dialogRef.current;

    if (dialog?.open) {
      dialog.close();
    }
  }

  return (
    <>
      <button
        ref={triggerRef}
        type="button"
        aria-haspopup="dialog"
        aria-controls="nf-auth-about-dialog"
        onClick={openDrawer}
        className="nf-auth-about-trigger nf-focusable inline-flex items-center gap-2 rounded-xl border px-5 py-3 text-base font-semibold"
      >
        <Info size={17} aria-hidden="true" />
        What's NexaFlow?
      </button>

      <dialog
        id="nf-auth-about-dialog"
        ref={dialogRef}
        tabIndex={-1}
        aria-labelledby="auth-about-title"
        aria-describedby="auth-about-description"
        className="nf-auth-about-drawer"
        onClose={() => triggerRef.current?.focus()}
        onKeyDown={(event) => {
          if (event.key !== "Tab") return;

          const dialog = event.currentTarget;

          const focusableElements = Array.from(
            dialog.querySelectorAll<HTMLElement>(
              'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
            )
          ).filter(
            (element) =>
              element.getAttribute("aria-hidden") !== "true" &&
              element.getClientRects().length > 0
          );

          if (focusableElements.length === 0) {
            event.preventDefault();
            dialog.focus();
            return;
          }

          const first = focusableElements[0];
          const last = focusableElements[focusableElements.length - 1];
          const active = document.activeElement;

          if (focusableElements.length === 1) {
            event.preventDefault();
            first.focus();
            return;
          }

          if (
            event.shiftKey &&
            (active === first || active === dialog || !dialog.contains(active))
          ) {
            event.preventDefault();
            last.focus();
            return;
          }

          if (
            !event.shiftKey &&
            (active === last || active === dialog || !dialog.contains(active))
          ) {
            event.preventDefault();
            first.focus();
          }
        }}
        onClick={(event) => {
          if (event.target === event.currentTarget) {
            closeDrawer();
          }
        }}
      >
        <div className="nf-auth-about-content">
          <div className="flex items-center justify-between gap-4">
            <AuthBrand />

            <button
              type="button"
              ref={closeButtonRef}
              aria-label="Close NexaFlow information"
              onClick={closeDrawer}
              className="nf-auth-about-close nf-focusable rounded-xl p-2.5"
            >
              <X size={21} aria-hidden="true" />
            </button>
          </div>

          <div className="nf-auth-about-intro">
            <p className="nf-auth-about-eyebrow">
              Business management platform
            </p>

            <h2
              id="auth-about-title"
              className="nf-auth-about-title"
            >
              Your business.
              <span>Connected.</span>
            </h2>

            <p
              id="auth-about-description"
              className="nf-auth-about-description"
            >
              Bring your operations, customers, inventory and insights
              together in one connected business workspace.
            </p>
          </div>

          <div className="nf-auth-about-features">
            {features.map(({ icon: Icon, title, description }) => (
              <article key={title} className="nf-auth-about-feature">
                <span className="nf-auth-about-feature-icon">
                  <Icon size={21} aria-hidden="true" />
                </span>

                <div className="min-w-0">
                  <h3 className="text-sm font-semibold">{title}</h3>
                  <p className="nf-text-muted mt-1 text-sm leading-relaxed">
                    {description}
                  </p>
                </div>
              </article>
            ))}
          </div>

          <p className="nf-auth-about-copyright">
            &copy; {new Date().getFullYear()} NexaFlow
          </p>
        </div>
      </dialog>
    </>
  );
}