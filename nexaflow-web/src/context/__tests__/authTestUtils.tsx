import { render } from "@testing-library/react";
import AuthProvider from "../AuthProvider";
import AuthTestConsumer from "./AuthTestConsumer";

export const mockUser = {
  sessionId: "1234567890abcdef1234567890abcdef",
  id: "user-123",
  email: "test@example.com",
  workspaces: [{
      id: "workspace-123",
      name: "Test Workspace",
      role: "Member",
    },
  ],
};

export function renderProvider() {
  return render(
    <AuthProvider>
      <AuthTestConsumer />
    </AuthProvider>,
  );
}