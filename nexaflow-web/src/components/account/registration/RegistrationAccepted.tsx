import { Link } from "react-router";
import {
  MailCheck,
  UserPlus,
  ShieldCheck,
  ArrowRight,
  Info,
} from "lucide-react";

import "../../../styles/registration-accepted.css";

export default function RegistrationAccepted() {
  return (
    <div className="nf-registration-accepted">
      <header className="nf-registration-accepted__heading">
        <span className="nf-registration-accepted__mail">
          <MailCheck size={30} aria-hidden="true" />
        </span>

        <h1>Check your email</h1>

        <p role="status" className="nf-text-secondary text-sm">
          Your next step depends on your account status.
        </p>
      </header>

      <div className="nf-registration-scenarios">
        <section
          className="nf-registration-scenario nf-registration-scenario--new"
          aria-labelledby="registration-new-heading"
        >
          <div className="nf-registration-scenario__header">
            <span className="nf-registration-scenario__icon">
              <UserPlus size={22} aria-hidden="true" />
            </span>

            <div>
              <h2
                id="registration-new-heading"
                className="nf-registration-scenario__heading"
              >
                New to NexaFlow?
              </h2>

              <p className="nf-registration-scenario__subtitle nf-text-secondary">
                Complete your registration
              </p>
            </div>
          </div>

          <p className="nf-registration-scenario__description">
            Open your verification email and use your registration
            password to activate your account.
          </p>

          <Link
            to="/register/resend"
            className="nf-registration-scenario__action nf-focusable"
          >
            Request another verification email
            <ArrowRight size={15} aria-hidden="true" />
          </Link>
        </section>

        <section
          className="nf-registration-scenario nf-registration-scenario--existing"
          aria-labelledby="registration-existing-heading"
        >
          <div className="nf-registration-scenario__header">
            <span className="nf-registration-scenario__icon">
              <ShieldCheck size={22} aria-hidden="true" />
            </span>

            <div>
              <h2
                id="registration-existing-heading"
                className="nf-registration-scenario__heading"
              >
                Already have an account?
              </h2>

              <p className="nf-registration-scenario__subtitle nf-text-secondary">
                Continue with your existing account
              </p>
            </div>
          </div>

          <p className="nf-registration-scenario__description">
            Already verified? No additional verification is needed.
            Sign in or recover your password.
          </p>

          <Link
            to="/forgot-password"
            className="nf-registration-scenario__action nf-focusable"
          >
            Forgot your password?
            <ArrowRight size={15} aria-hidden="true" />
          </Link>
        </section>
      </div>

      <Link
        to="/login"
        replace
        className="nf-registration-accepted__signin nf-focusable"
      >
        Back to sign in
        <ArrowRight size={17} aria-hidden="true" />
      </Link>

      <p className="nf-registration-accepted__hint">
        <Info size={15} aria-hidden="true" />
        Remember to check your spam folder.
      </p>
    </div>
  );
}