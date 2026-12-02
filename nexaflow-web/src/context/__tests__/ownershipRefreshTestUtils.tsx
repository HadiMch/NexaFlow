import type { ReactNode } from "react";

import AuthProvider from "../AuthProvider";

import type {
  AuthenticatedUser,
} from "../../services/authService";

export const workspaceId =
  "11111111-1111-4111-8111-111111111111";

export const sessionId =
  "1234567890abcdef1234567890abcdef";

export function makeUser(
  role: string,
  id = "ownership-user",
  session = sessionId,
): AuthenticatedUser {
  return {
    id,
    sessionId: session,
    email: `${id}@example.com`,
    workspaces: [
      {
        id: workspaceId,
        name: "Engineering",
        role,
      },
    ],
  };
}

export function wrapper({ children }: { children: ReactNode }) {
  return <AuthProvider>{children}</AuthProvider>;
}
