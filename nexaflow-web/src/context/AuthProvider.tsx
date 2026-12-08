import {
  useCallback,
  useMemo,
  useState,
  type ReactNode,
} from "react";

import { AuthContext } from "./AuthContext";
import useAuthSession from "../hooks/useAuthSession";
import MfaRecoveryCodesDialog from "../components/account/MfaRecoveryCodesDialog";
import { validateRecoveryCodes } from "../utils/mfaValidation";
import { notifySessionExpired } from "../services/apiSecurity/sessionEvents";

interface AuthProviderProps {
  children: ReactNode;
}

export default function AuthProvider({
  children,
}: AuthProviderProps) {
  const auth = useAuthSession();

  const [recoveryCodes, setRecoveryCodes] =
    useState<string[] | null>(null);

  const presentMfaRecoveryCodes = useCallback(
    (codes: string[]) => {
      try {
        setRecoveryCodes(validateRecoveryCodes(codes));
      } finally {
        notifySessionExpired();
      }
    },
    [],
  );

  const finishRecoveryCodes = useCallback(() => {
    setRecoveryCodes(null);
  }, []);

  const value = useMemo(
    () => ({
      ...auth,
      presentMfaRecoveryCodes,
    }),
    [auth, presentMfaRecoveryCodes],
  );

  return (
    <AuthContext.Provider value={value}>
      {children}

      {recoveryCodes && (
        <MfaRecoveryCodesDialog
          codes={recoveryCodes}
          onFinish={finishRecoveryCodes}
        />
      )}
    </AuthContext.Provider>
  );
}
