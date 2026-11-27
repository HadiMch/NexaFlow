import { Link } from "react-router";
import { TriangleAlert } from "lucide-react";

import VerificationLayout from "./VerificationLayout";

import {
  FORGOT_PASSWORD_PATH,
} from "../../utils/passwordResetVerification";

export default function PasswordResetUnavailable() {
  return (
    <VerificationLayout>
      <TriangleAlert
        size={36}
        className="text-amber-500"
        aria-hidden="true"
      />

      <h1 className="nf-text-primary text-2xl font-bold">
        Recovery link unavailable
      </h1>

      <p className="nf-text-secondary text-sm">
        Open the original recovery link from your email,
        or request a new password reset.
      </p>

      <Link
        to={FORGOT_PASSWORD_PATH}
        replace
        className="nf-button-primary nf-focusable rounded-xl px-5 py-3 text-sm font-semibold"
      >
        Request a new recovery link
      </Link>
    </VerificationLayout>
  );
}
