import { useLayoutEffect } from "react";
import { useLocation } from "react-router";

import {
  captureRegistrationVerification,
  clearRegistrationVerification,
} from "../services/accountRegistrationVerificationSession";

import {
  REGISTRATION_VERIFICATION_PATH,
} from "../utils/accountRegistrationVerification";

export default function RegistrationVerificationLifecycle() {
  const { pathname, hash, search } = useLocation();

  useLayoutEffect(() => {
    if (pathname === REGISTRATION_VERIFICATION_PATH) {
      captureRegistrationVerification();
    } else {
      clearRegistrationVerification();
    }
  }, [pathname, hash, search]);

  useLayoutEffect(() => {
    function handlePageHide() {
      clearRegistrationVerification();
    }

    window.addEventListener("pagehide", handlePageHide);

    return () => {
      window.removeEventListener("pagehide", handlePageHide);
    };
  }, []);

  return null;
}
