import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";

import { AuthContext } from "../../context/AuthContext";
import type { AuthContextValue } from "../../context/AuthContext";

import { getWorkspaceId } from "../../services/workspaceSelection";

import CustomerRowActions from "../customers/CustomerRowActions";
import ProductRowActions from "../inventory/ProductRowActions";
import TaskRowActions from "../tasks/TaskRowActions";
import ActivityRowActions from "../customerActivities/ActivityRowActions";

import type { Customer } from "../../types/customer";
import type { Product } from "../../types/product";
import type { BusinessTask } from "../../types/businessTask";
import type { CustomerActivity } from "../../types/customerActivity";

vi.mock("../../services/workspaceSelection", () => ({
  getWorkspaceId: vi.fn(),
}));

const user = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "user-123",
  email: "test@example.com",
  workspaces: [
    {
      id: "workspace-member",
      name: "Member Workspace",
      role: "Member",
    },
    {
      id: "workspace-admin",
      name: "Admin Workspace",
      role: "Admin",
    },
    {
      id: "workspace-owner",
      name: "Owner Workspace",
      role: "Owner",
    },
  ],
};

const noop = vi.fn();

const customer = {
  id: 1,
  name: "Test Customer",
} as Customer;

const product = {
  id: 2,
  name: "Test Product",
} as Product;

const task = {
  id: 3,
  title: "Test Task",
} as BusinessTask;

const activity = {
  id: 4,
  type: "Call",
} as CustomerActivity;

const components = [
  {
    name: "Customers",
    element: (
      <CustomerRowActions
        customer={customer}
        deletingId={null}
        onEdit={noop}
        onDelete={noop}
        onViewActivities={noop}
      />
    ),
  },
  {
    name: "Inventory",
    element: (
      <ProductRowActions
        product={product}
        deletingId={null}
        onEdit={noop}
        onDelete={noop}
      />
    ),
  },
  {
    name: "Business Tasks",
    element: (
      <TaskRowActions
        task={task}
        deletingId={null}
        onEdit={noop}
        onDelete={noop}
      />
    ),
  },
  {
    name: "CRM Activities",
    element: (
      <ActivityRowActions
        activity={activity}
        deletingId={null}
        onEdit={noop}
        onDelete={noop}
      />
    ),
  },
];

function renderWithAuth(
  element: React.ReactNode,
  currentUser: typeof user | null = user,
) {
  const context: AuthContextValue = {
    user: currentUser,
    status: currentUser ? "authenticated" : "anonymous",
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };

  return render(
    <AuthContext.Provider value={context}>{element}</AuthContext.Provider>,
  );
}

describe("Workspace row-action authorization", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  for (const component of components) {
    describe(component.name, () => {
      it("hides Delete for Members but preserves Edit", () => {
        vi.mocked(getWorkspaceId).mockReturnValue("workspace-member");

        renderWithAuth(component.element);

        expect(
          screen.getByRole("button", { name: "Edit" }),
        ).toBeInTheDocument();

        expect(
          screen.queryByRole("button", { name: "Delete" }),
        ).not.toBeInTheDocument();
      });

      it("shows Delete for Admins", () => {
        vi.mocked(getWorkspaceId).mockReturnValue("workspace-admin");

        renderWithAuth(component.element);

        expect(
          screen.getByRole("button", { name: "Delete" }),
        ).toBeInTheDocument();
      });

      it("shows Delete for Owners", () => {
        vi.mocked(getWorkspaceId).mockReturnValue("workspace-owner");

        renderWithAuth(component.element);

        expect(
          screen.getByRole("button", { name: "Delete" }),
        ).toBeInTheDocument();
      });

      it("hides Delete for an unauthorized workspace", () => {
        vi.mocked(getWorkspaceId).mockReturnValue("workspace-unknown");

        renderWithAuth(component.element);

        expect(
          screen.queryByRole("button", { name: "Delete" }),
        ).not.toBeInTheDocument();
      });

      it("hides Delete without an authenticated user", () => {
        vi.mocked(getWorkspaceId).mockReturnValue("workspace-admin");

        renderWithAuth(component.element, null);

        expect(
          screen.queryByRole("button", { name: "Delete" }),
        ).not.toBeInTheDocument();
      });

      it("updates permissions after workspace selection changes", () => {
        vi.mocked(getWorkspaceId).mockReturnValue("workspace-member");

        const { rerender } = renderWithAuth(component.element);

        expect(
          screen.queryByRole("button", { name: "Delete" }),
        ).not.toBeInTheDocument();

        vi.mocked(getWorkspaceId).mockReturnValue("workspace-owner");

        const context: AuthContextValue = {
          user,
          status: "authenticated",
          login: vi.fn(),
          logout: vi.fn(),
          refreshSession: vi.fn(),
        };

        rerender(
          <AuthContext.Provider value={context}>
            {component.element}
          </AuthContext.Provider>,
        );

        expect(
          screen.getByRole("button", { name: "Delete" }),
        ).toBeInTheDocument();
      });
    });
  }
});
