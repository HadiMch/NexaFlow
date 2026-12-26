import { useState } from "react";
import { Link } from "react-router";
import {
  Layers3,
  ChartNoAxesCombined,
  UsersRound,
  ShieldCheck,
  Boxes,
} from "lucide-react";

import AuthLayout from "../components/auth/AuthLayout";
import RegistrationForm from "../components/account/registration/RegistrationForm";
import RegistrationAccepted from "../components/account/registration/RegistrationAccepted";
import useAccountRegistration from "../hooks/useAccountRegistration";

import type {
  RegisterAccountRequest,
} from "../types/accountRegistration";

function emptyRegistration(): RegisterAccountRequest {
  return {
    displayName: "",
    email: "",
    password: "",
    confirmPassword: "",
    workspaceName: "",
    profilePhoto: null,
  };
}

function RegistrationBrandPanel() {
  const features = [
    {
      icon: Layers3,
      title: "Connected operations",
      description: "Manage your inventory, customers and daily tasks in one workspace.",
    },
    {
      icon: ChartNoAxesCombined,
      title: "Business intelligence",
      description: "Understand your performance through clear, actionable insights.",
    },
    {
      icon: UsersRound,
      title: "Built for collaboration",
      description: "Bring your team together with shared workspaces and access controls.",
    },
  ];

  return (
    <aside className="nf-register-brand-panel">
      <div className="nf-register-brand-inner">
        <div className="nf-register-wordmark">
          <span className="nf-register-brand-symbol">
            <Boxes size={26} strokeWidth={1.8} aria-hidden="true" />
          </span>
          <span>NexaFlow</span>
        </div>

        <div className="nf-register-brand-intro">
          <p className="nf-register-eyebrow">
            BUSINESS MANAGEMENT PLATFORM
          </p>

          <h2>
            Run your business.
            <span>Move forward.</span>
          </h2>

          <p className="nf-register-brand-description">
            One connected workspace for the people,
            processes and decisions that drive your business.
          </p>
        </div>

        <div className="nf-register-benefits">
          {features.map(({ icon: Icon, title, description }) => (
            <div className="nf-register-benefit" key={title}>
              <span className="nf-register-benefit-icon">
                <Icon size={21} strokeWidth={1.7} aria-hidden="true" />
              </span>

              <div>
                <h3>{title}</h3>
                <p>{description}</p>
              </div>
            </div>
          ))}
        </div>

        <div className="nf-register-brand-security">
          <ShieldCheck size={18} aria-hidden="true" />
          <span>Secure access. Controlled collaboration.</span>
        </div>
      </div>

      <div className="nf-register-decoration" aria-hidden="true">
        <svg
          viewBox="0 0 800 300"
          preserveAspectRatio="none"
          fill="none"
        >
          {Array.from({ length: 24 }, (_, index) => (
            <path
              key={index}
              d={`M -80 ${170 + index * 5}
                  C 180 ${-50 + index * 6},
                    360 ${350 - index * 3},
                    880 ${25 + index * 6}`}
              stroke="currentColor"
              strokeWidth="0.7"
              opacity={0.12 + index * 0.012}
            />
          ))}
        </svg>
      </div>
    </aside>
  );
}

export default function Register() {
  const registration = useAccountRegistration();

  const [values, setValues] = useState<RegisterAccountRequest>(
    emptyRegistration,
  );

  async function handleSubmit(): Promise<void> {
    const accepted = await registration.submit(values);

    setValues((current) =>
      accepted
        ? emptyRegistration()
        : {
            ...current,
            password: "",
            confirmPassword: "",
          },
    );
  }

  return (
    <AuthLayout
      wide={!registration.completed}
      hideHeader={!registration.completed}
    >
      {registration.completed ? (
        <section className="nf-surface nf-auth-recovery-card nf-registration-accepted-card flex w-full flex-col items-center text-center">
          <RegistrationAccepted />
        </section>
      ) : (
        <div className="nf-register-enterprise">
          <RegistrationBrandPanel />

          <section className="nf-register-form-panel">
            <div className="nf-register-signin-position">
              <span className="nf-text-muted">
                Already registered?
              </span>

              <Link
                to="/login"
                replace
                className="nf-focusable nf-registration-link"
              >
                Sign in
              </Link>
            </div>
            <div className="nf-registration-layout">
              <div className="nf-registration-heading">
                <h1>Create your account</h1>
              </div>

              <RegistrationForm
                values={values}
                submitting={registration.submitting}
                error={registration.error}
                onChange={setValues}
                onSubmit={handleSubmit}
              />

              <div className="nf-registration-footer">
                <Link
                  to="/register/resend"
                  className="nf-focusable nf-registration-link"
                >
                  Resend verification email
                </Link>
              </div>
            </div>
          </section>
        </div>
      )}
    </AuthLayout>
  );
}
