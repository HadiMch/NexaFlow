import type { ReactNode } from "react";


import AuthAboutDrawer from "./AuthAboutDrawer";


import "../../styles/auth-layout.css";

interface AuthLayoutProps {
  children: ReactNode;
  wide?: boolean;
  hideHeader?: boolean;
  headerAction?: ReactNode;
}

export default function AuthLayout({ children, wide = false, hideHeader = false, headerAction }: AuthLayoutProps) {
  return (
    <main
      className="nf-auth-page relative flex min-h-dvh flex-col"
      style={{
        background: "var(--nf-background)",
        color: "var(--nf-text)",
      }}
    >
      <div className="nf-auth-atmosphere" aria-hidden="true" />

      {!hideHeader && (<header className="nf-auth-header flex w-full items-center justify-between gap-4 px-6 py-3 sm:px-8 lg:px-10">
        <AuthAboutDrawer />
        {headerAction}
      </header>)}

      <section className="nf-auth-main flex flex-1 items-center justify-center px-5 sm:px-8">
        <div className={`nf-auth-content w-full ${wide ? "nf-auth-content-wide" : "max-w-md"}`}>
          {children}
        </div>
      </section>

      <footer className="nf-auth-footer nf-text-muted px-5 py-2 text-center text-xs">
        <span>
          &copy; {new Date().getFullYear()} NexaFlow. Secure access to your business workspace.
        </span>
      </footer>
    </main>
  );
}