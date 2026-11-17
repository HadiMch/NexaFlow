import { render } from "@testing-library/react";
import AuthProvider from "../AuthProvider";
import AuthTestConsumer from "./AuthTestConsumer";

export const mockUser = {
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