import { Link } from "react-router";
import { MailCheck } from "lucide-react";

export default function RegistrationAccepted() {
  return (
    <>
      <MailCheck
        size={36}
        className="text-emerald-500"
        aria-hidden="true"
      />

      <h1 className="nf-text-primary text-2xl font-bold">
        Check your email
      </h1>

      <p role="status" className="nf-text-secondary text-sm">
        If the account is eligible, a verification email will be sent.
        Check your inbox and spam folder.
      </p>

      <p className="nf-text-muted text-sm">
        You will need your registration password to verify your account.
        You can sign in after verification is completed.
      </p>

      <Link
        to="/register/resend"
        className="nf-focusable text-sm font-semibold text-indigo-500"
      >
        Request another verification email
      </Link>
    </>
  );
}
