import type { ReactNode } from "react";
import AuthLayout from "../auth/AuthLayout";

export default function VerificationLayout({
  children,
}: {
  children: ReactNode;
}) {
  return (
    <AuthLayout>
      <section className="nf-surface nf-auth-recovery-card flex w-full flex-col items-center text-center">
        {children}
      </section>
    </AuthLayout>
  );
}