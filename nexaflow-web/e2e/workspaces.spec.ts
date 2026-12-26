import { expect, test } from "@playwright/test";

const SESSION_ID = "11111111111111111111111111111111";
const OWNER_ID = "11111111-1111-4111-8111-111111111111";
const MEMBER_ID = "22222222-2222-4222-8222-222222222222";
const DELETED_ID = "33333333-3333-4333-8333-333333333333";

type WorkspaceRecord = {
  id: string;
  name: string;
  role: "Owner" | "Admin" | "Member";
  createdAt: string;
  lifecycleStatus: "Active" | "PendingDeletion";
  deletionRequestedAt: string | null;
  purgeEligibleAt: string | null;
};

type MemberRecord = {
  userId: string;
  email: string;
  role: "Owner" | "Member";
  joinedAt: string;
};

type InvitationRecord = {
  id: string;
  recipientEmail: string;
  createdAt: string;
  expiresAt: string;
  status: "Pending";
};

let workspaceRows: WorkspaceRecord[];
let memberRows: MemberRecord[];
let invitationRows: InvitationRecord[];

test.beforeEach(async ({ page }) => {
  workspaceRows = [
    {
      id: OWNER_ID,
      name: "Engineering",
      role: "Owner",
      createdAt: "2026-11-23T10:00:00Z",
      lifecycleStatus: "Active",
      deletionRequestedAt: null,
      purgeEligibleAt: null,
    },
    {
      id: MEMBER_ID,
      name: "Sales",
      role: "Member",
      createdAt: "2026-11-24T10:00:00Z",
      lifecycleStatus: "Active",
      deletionRequestedAt: null,
      purgeEligibleAt: null,
    },
    {
      id: DELETED_ID,
      name: "Archived",
      role: "Owner",
      createdAt: "2026-11-20T10:00:00Z",
      lifecycleStatus: "PendingDeletion",
      deletionRequestedAt: "2026-12-16T18:00:00Z",
      purgeEligibleAt: "2027-01-15T18:00:00Z",
    },
  ];

  memberRows = [
    {
      userId: "test-user",
      email: "owner@example.com",
      role: "Owner",
      joinedAt: "2026-11-23T10:00:00Z",
    },
    {
      userId: "member-123",
      email: "member@example.com",
      role: "Member",
      joinedAt: "2026-11-24T10:00:00Z",
    },
  ];

  invitationRows = [];

  await page.addInitScript((sessionId) => {
    sessionStorage.setItem(
      "nexaflow-account-session-v1",
      sessionId,
    );

    if (!localStorage.getItem("nexaflow-theme")) {
      localStorage.setItem("nexaflow-theme", "dark");
    }
  }, SESSION_ID);

  await page.route("**/api/**", async (route) => {
    const request = route.request();
    const method = request.method();
    const url = new URL(request.url());
    const path = url.pathname.replace(/^\/api/, "");

    if (path === "/auth/csrf" && method === "GET") {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          token: "synthetic-csrf-token",
        }),
      });
      return;
    }

    if (path === "/auth/me" && method === "GET") {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          id: "test-user",
          sessionId: SESSION_ID,
          email: "owner@example.com",
          workspaces: workspaceRows
            .filter((item) => item.lifecycleStatus === "Active")
            .map(({ id, name, role }) => ({ id, name, role })),
        }),
      });
      return;
    }

    if (path === "/workspaces" && method === "GET") {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify(workspaceRows),
      });
      return;
    }

    if (path === "/workspaces" && method === "POST") {
      const payload = request.postDataJSON() as { name: string };
      const name = payload.name.trim();

      if (workspaceRows.some(
        (item) =>
          item.lifecycleStatus === "Active" &&
          item.name.toLowerCase() === name.toLowerCase(),
      )) {
        await route.fulfill({
          status: 409,
          contentType: "application/json",
          body: JSON.stringify({ message: "Duplicate workspace." }),
        });
        return;
      }

      const created: WorkspaceRecord = {
        id: "55555555-5555-4555-8555-555555555555",
        name,
        role: "Owner",
        createdAt: new Date().toISOString(),
        lifecycleStatus: "Active",
        deletionRequestedAt: null,
        purgeEligibleAt: null,
      };

      workspaceRows.push(created);

      await route.fulfill({
        status: 201,
        contentType: "application/json",
        body: JSON.stringify(created),
      });
      return;
    }

    const restoreMatch = path.match(
      /^\/workspaces\/([^/]+)\/restore$/,
    );

    if (restoreMatch && method === "POST") {
      const item = workspaceRows.find(
        (workspace) => workspace.id === restoreMatch[1],
      );

      if (!item) {
        await route.fulfill({ status: 404, body: "{}" });
        return;
      }

      item.lifecycleStatus = "Active";
      item.deletionRequestedAt = null;
      item.purgeEligibleAt = null;

      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          workspaceId: item.id,
          restoredAt: new Date().toISOString(),
        }),
      });
      return;
    }

    const pendingTransferMatch = path.match(
      /^\/workspaces\/([^/]+)\/ownership-transfers\/pending$/,
    );

    if (pendingTransferMatch && method === "GET") {
      await route.fulfill({
        status: 404,
        contentType: "application/json",
        body: JSON.stringify({ message: "No pending transfer." }),
      });
      return;
    }

    const invitationMatch = path.match(
      /^\/workspaces\/([^/]+)\/invitations(?:\/([^/]+))?$/,
    );

    if (invitationMatch) {
      if (method === "GET") {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify(invitationRows),
        });
        return;
      }

      if (method === "POST" && !invitationMatch[2]) {
        const payload = request.postDataJSON() as { email: string };

        invitationRows.push({
          id: "66666666-6666-4666-8666-666666666666",
          recipientEmail: payload.email,
          createdAt: new Date().toISOString(),
          expiresAt: new Date(
            Date.now() + 7 * 86400000,
          ).toISOString(),
          status: "Pending",
        });

        await route.fulfill({
          status: 202,
          contentType: "application/json",
          body: JSON.stringify({}),
        });
        return;
      }
    }

    const membersMatch = path.match(
      /^\/workspaces\/([^/]+)\/members$/,
    );

    if (membersMatch && method === "GET") {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify(memberRows),
      });
      return;
    }

    const workspaceMatch = path.match(
      /^\/workspaces\/([^/]+)$/,
    );

    if (workspaceMatch) {
      const item = workspaceRows.find(
        (workspace) => workspace.id === workspaceMatch[1],
      );

      if (!item) {
        await route.fulfill({ status: 404, body: "{}" });
        return;
      }

      if (method === "PATCH") {
        const payload = request.postDataJSON() as { name: string };
        const name = payload.name.trim();

        if (workspaceRows.some(
          (other) =>
            other.id !== item.id &&
            other.lifecycleStatus === "Active" &&
            other.name.toLowerCase() === name.toLowerCase(),
        )) {
          await route.fulfill({ status: 409, body: "{}" });
          return;
        }

        item.name = name;

        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify(item),
        });
        return;
      }

      if (method === "DELETE") {
        item.lifecycleStatus = "PendingDeletion";
        item.deletionRequestedAt = new Date().toISOString();
        item.purgeEligibleAt = new Date(
          Date.now() + 30 * 86400000,
        ).toISOString();

        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({
            workspaceId: item.id,
            deletionRequestedAt: item.deletionRequestedAt,
            purgeEligibleAt: item.purgeEligibleAt,
          }),
        });
        return;
      }
    }

    await route.fulfill({
      status: 404,
      contentType: "application/json",
      body: JSON.stringify({ message: "Not found." }),
    });
  });

  await page.goto("/workspaces");

  await expect(
    page.getByRole("heading", { name: "Your workspaces." }),
  ).toBeVisible();
});

test.describe("Workspaces browser acceptance", () => {
  test("loads workspace statistics and filters active and deleted workspaces", async ({ page }) => {
    const stats = page.locator(".workspace-hub__stat-value");

    await expect(stats).toHaveCount(3);
    await expect(stats.nth(0)).toHaveText("2");
    await expect(stats.nth(1)).toHaveText("1");
    await expect(stats.nth(2)).toHaveText("1");

    await expect(page.getByRole("heading", { name: "Engineering", exact: true }))
      .toBeVisible();

    await page.getByRole("button", {
      name: /Recently Deleted/i,
    }).click();

    await expect(page.getByText("Archived", { exact: true }))
      .toBeVisible();

    await expect(page.getByRole("heading", { name: "Engineering", exact: true }))
      .toHaveCount(0);

    await page.getByRole("button", {
      name: /^Active/i,
    }).click();

    await expect(page.getByRole("heading", { name: "Engineering", exact: true }))
      .toBeVisible();
  });

  test("searches workspace names without changing the selected view", async ({ page }) => {
    const search = page.getByRole("textbox", {
      name: "Search workspaces",
    });

    await search.fill("Sales");

    await expect(page.getByRole("heading", { name: "Sales", exact: true }))
      .toBeVisible();

    await expect(page.getByRole("heading", { name: "Engineering", exact: true }))
      .toHaveCount(0);

    await search.fill("does-not-exist");

    await expect(page.getByRole("heading", { name: "Sales", exact: true }))
      .toHaveCount(0);

    await search.clear();

    await expect(page.getByRole("heading", { name: "Engineering", exact: true }))
      .toBeVisible();
  });

  test("creates and renames a workspace", async ({ page }) => {
    await page.getByRole("textbox", {
      name: /Workspace name/i,
    }).fill("Product Team");

    await page.getByRole("button", {
      name: "Create",
    }).click();

    const card = page.getByRole("article", {
      name: "Product Team workspace",
    });

    await expect(card).toBeVisible();

    await card.getByRole("button", {
      name: "Rename",
    }).click();

    await card.getByRole("textbox", {
      name: /New workspace name/i,
    }).fill("Product Operations");

    await card.getByRole("button", {
      name: "Save",
    }).click();

    const renamedCard = page.getByRole("article", {
      name: "Product Operations workspace",
    });

    await expect(renamedCard.getByText("Product Operations", {
      exact: true,
    })).toBeVisible();

    await expect(
      page.getByText("Workspace renamed successfully."),
    ).toBeVisible();
  });

  test("rejects duplicate workspace names safely", async ({ page }) => {
    await page.getByRole("textbox", {
      name: /Workspace name/i,
    }).fill("Engineering");

    await page.getByRole("button", {
      name: "Create",
    }).click();

    await expect(page.getByRole("alert"))
      .toHaveText("Unable to create workspace.");

    await expect(
      page.getByRole("heading", { name: "Engineering", exact: true }),
    ).toHaveCount(1);
  });

  test("requires deletion confirmation and supports workspace restoration", async ({ page }) => {
    const card = page.locator(".workspace-card")
      .filter({ hasText: "Engineering" });

    await card.getByRole("button", {
      name: "Delete workspace",
    }).click();

    await expect(card.getByRole("group", {
      name: "Confirm workspace deletion",
    })).toBeVisible();

    await expect(card.getByRole("button", {
      name: "Confirm deletion",
    })).toBeVisible();

    await card.getByRole("button", {
      name: "Confirm deletion",
    }).click();

    await expect(
      page.getByText(
        "Workspace deletion requested. You can restore it during the recovery period.",
      ),
    ).toBeVisible();

    await page.getByRole("button", {
      name: /Recently Deleted/i,
    }).click();

    const deletedCard = page.locator(".workspace-card")
      .filter({ hasText: "Engineering" });

    await expect(deletedCard).toBeVisible();

    await expect(deletedCard.getByText("Pending deletion"))
      .toBeVisible();

    await deletedCard.getByRole("button", {
      name: "Restore workspace",
    }).click();

    await expect(
      page.getByText("Workspace restored successfully."),
    ).toBeVisible();

    await page.getByRole("button", {
      name: /^Active/i,
    }).click();

    await expect(page.getByRole("heading", {
      name: "Engineering",
      exact: true,
    })).toBeVisible();
  });

  test("opens members and submits a consent-based invitation using keyboard and mouse", async ({ page }) => {
    const card = page.locator(".workspace-card")
      .filter({ hasText: "Engineering" });

    const toggle = card.getByRole("button", {
      name: /^(View|Hide) members$/,
    });

    await toggle.focus();
    await page.keyboard.press("Enter");

    await expect(toggle).toHaveAttribute("aria-expanded", "true");

    const panel = card.getByRole("region", {
      name: "Workspace members",
    });

    await expect(panel).toBeVisible();

    await expect(panel.getByText("member@example.com", {
      exact: true,
    })).toBeVisible();

    await panel.getByRole("textbox", {
      name: /Recipient email/i,
    }).fill("invitee@example.com");

    await panel.getByRole("button", {
      name: /Send Invitation/i,
    }).click();

    await expect(
      panel.getByText(
        /Invitation request submitted for invitee@example\.com\./,
      ),
    ).toBeVisible();
  });

  test("opens and refreshes the ownership transfer panel", async ({ page }) => {
    const card = page.locator(".workspace-card")
      .filter({ hasText: "Engineering" });

    await card.getByRole("button", {
      name: "Ownership transfer",
    }).click();

    const panel = card.getByRole("region", {
      name: "Workspace ownership transfer",
    });

    await expect(panel).toBeVisible();

    await panel.getByRole("button", {
      name: "Refresh transfer",
    }).click();

    await expect(panel.getByRole("button", {
      name: "Refresh transfer",
    })).toBeVisible();
  });

  test("supports light and dark themes and all supplied responsive widths without horizontal overflow", async ({ page }) => {
    const pageErrors: string[] = [];

    page.on("pageerror", (error) => {
      pageErrors.push(error.message);
    });

    await page.evaluate(() => {
      localStorage.setItem("nexaflow-theme", "light");
    });

    await page.reload();

    await expect(page.locator("html"))
      .toHaveAttribute("data-theme", "light");

    await page.evaluate(() => {
      localStorage.setItem("nexaflow-theme", "dark");
    });

    await page.reload();

    await expect(page.locator("html"))
      .toHaveAttribute("data-theme", "dark");

    for (const width of [352, 486, 718, 1440]) {
      await page.setViewportSize({
        width,
        height: 1000,
      });

      const overflow = await page.evaluate(
        () => document.documentElement.scrollWidth > window.innerWidth,
      );

      expect(
        overflow,
        `Unexpected horizontal overflow at ${width}px.`,
      ).toBe(false);
    }

    expect(pageErrors).toEqual([]);
  });
});