import { useLayoutEffect, useRef } from "react";
import { useLocation } from "react-router";

import { useAuth } from "../context/AuthContext";

import {
  clearEmailChangeVerification,
} from "../services/emailChangeVerificationSession";

import {
  isEmailChangeVerificationNavigation,
} from "../utils/emailChangeNavigation";

import {
  shouldClearVerificationOnAuthTransition,
} from "../utils/emailChangeAuthTransition";

export default function EmailChangeVerificationLifecycle() {
  const { pathname, state } = useLocation();

  const { status, user } = useAuth();

  const previousUserId = useRef<string | null>(null);

  const currentUserId = user?.id ?? null;

  useLayoutEffect(() => {
    if (!isEmailChangeVerificationNavigation(pathname, state)) {
      clearEmailChangeVerification();
    }
  }, [pathname, state]);

  useLayoutEffect(() => {
    if (
      shouldClearVerificationOnAuthTransition(
        previousUserId.current,
        status,
        currentUserId,
      )
    ) {
      clearEmailChangeVerification();
    }

    if (status === "authenticated") {
      previousUserId.current = currentUserId;
    } else if (status === "anonymous") {
      previousUserId.current = null;
    }
  }, [status, currentUserId]);

  useLayoutEffect(() => {
    function handlePageHide() {
      clearEmailChangeVerification();
    }

    window.addEventListener("pagehide", handlePageHide);

    return () => {
      window.removeEventListener("pagehide", handlePageHide);
    };
  }, []);

  return null;
}
