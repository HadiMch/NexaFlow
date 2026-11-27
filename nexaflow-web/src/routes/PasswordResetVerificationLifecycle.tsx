import { useLayoutEffect } from "react";
import { useLocation } from "react-router";

import {
  capturePasswordResetVerification,
  clearPasswordResetVerification,
} from "../services/passwordResetVerificationSession";

import {
  PASSWORD_RESET_VERIFICATION_PATH,
} from "../utils/passwordResetVerification";

export default function PasswordResetVerificationLifecycle() {
  const { pathname, hash, search } = useLocation();

  useLayoutEffect(() => {
    if (pathname === PASSWORD_RESET_VERIFICATION_PATH) {
      capturePasswordResetVerification();
    } else {
      clearPasswordResetVerification();
    }
  }, [pathname, hash, search]);

  useLayoutEffect(() => {
    function handlePageHide() {
      clearPasswordResetVerification();
    }

    window.addEventListener("pagehide", handlePageHide);

    return () => {
      window.removeEventListener("pagehide", handlePageHide);
    };
  }, []);

  return null;
}
