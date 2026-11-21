import type { ReactNode } from "react";

import { AuthContext } from "./AuthContext";
import useAuthSession from "../hooks/useAuthSession";

interface AuthProviderProps {
  children: ReactNode;
}

export default function AuthProvider({ children }: AuthProviderProps) {
  const auth = useAuthSession();

  return <AuthContext.Provider value={auth}>{children}</AuthContext.Provider>;
}
