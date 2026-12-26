import { expect, test } from "@playwright/test";

let requestStatus = 202;
let requestDelayMs = 0;
let requestCount = 0;
let requestBody: unknown;
let requestHeaders: Record<string, string> = {};

let confirmationStatus = 200;
let confirmationDelayMs = 0;
let confirmationCount = 0;
let confirmationBody: unknown;
let confirmationHeaders: Record<string, string> = {};

const requestId = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";
const token = "SyntheticVerificationToken";
const password = "SecureRecoveryPassword!2026";

test.beforeEach(async ({ page }) => {
  requestStatus = 202;
  requestDelayMs = 0;
  requestCount = 0;
  requestBody = undefined;
  requestHeaders = {};

  confirmationStatus = 200;
  confirmationDelayMs = 0;
  confirmationCount = 0;
  confirmationBody = undefined;
  confirmationHeaders = {};

  await page.route("**/api/**", async (route) => {
    const request = route.request();
    const url = new URL(request.url());

    if (
      url.pathname === "/api/auth/csrf" &&
      request.method() === "GET"
    ) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          token: "synthetic-csrf-token",
        }),
      });
      return;
    }

    if (
      url.pathname === "/api/account/password-reset/request" &&
      request.method() === "POST"
    ) {
      requestCount++;
      requestBody = request.postDataJSON();
      requestHeaders = request.headers();

      if (requestDelayMs > 0) {
        await new Promise((resolve) =>
          setTimeout(resolve, requestDelayMs),
        );
      }

      await route.fulfill({
        status: requestStatus,
        contentType: "application/json",
        body: JSON.stringify({}),
      });
      return;
    }

    if (
      url.pathname === "/api/account/password-reset/confirm" &&
      request.method() === "POST"
    ) {
      confirmationCount++;
      confirmationBody = request.postDataJSON();
      confirmationHeaders = request.headers();

      if (confirmationDelayMs > 0) {
        await new Promise((resolve) =>
          setTimeout(resolve, confirmationDelayMs),
        );
      }

      await route.fulfill({
        status: confirmationStatus,
        contentType: "application/json",
        body: JSON.stringify({
          message: "Password reset successfully.",
          requiresReauthentication: true,
        }),
      });
      return;
    }

    await route.fulfill({
      status: 401,
      contentType: "application/json",
      body: JSON.stringify({
        message: "Unauthenticated",
      }),
    });
  });

  await page.goto("/forgot-password");
});

test.describe("Password recovery - browser acceptance", () => {
  test("renders the recovery page correctly", async ({ page }) => {
    await expect(
      page.getByRole("heading", {
        name: "Forgot your password?",
      }),
    ).toBeVisible();

    await expect(
      page.locator('input[name="email"]'),
    ).toBeVisible();

    await expect(
      page.getByRole("button", {
        name: "Send recovery instructions",
      }),
    ).toBeDisabled();
  });

  test("enables submission only for a valid email", async ({ page }) => {
    const email = page.locator('input[name="email"]');
    const submit = page.locator('form button[type="submit"]');

    await email.fill("invalid-email");
    await expect(submit).toBeDisabled();

    await email.fill("recovery@example.com");
    await expect(submit).toBeEnabled();

    await email.fill("");
    await expect(submit).toBeDisabled();
  });

  test("submits the normalized email with a valid CSRF token", async ({
    page,
  }) => {
    const email = page.locator('input[name="email"]');
    const submit = page.locator('form button[type="submit"]');

    await email.fill("recovery@example.com");

    const responsePromise = page.waitForResponse((response) =>
      response.url().endsWith(
        "/api/account/password-reset/request",
      ),
    );

    await submit.click();

    const response = await responsePromise;

    expect([200, 202]).toContain(response.status());
    expect(requestCount).toBe(1);
    expect(requestBody).toEqual({
      email: "recovery@example.com",
    });
    expect(requestHeaders["x-csrf-token"]).toBe(
      "synthetic-csrf-token",
    );
  });

  test("displays a safe rate-limit message", async ({ page }) => {
    requestStatus = 429;

    await page.locator('input[name="email"]').fill(
      "recovery@example.com",
    );

    const responsePromise = page.waitForResponse((response) =>
      response.url().endsWith(
        "/api/account/password-reset/request",
      ),
    );

    await page.locator('form button[type="submit"]').click();
    await responsePromise;

    await expect(page.getByRole("alert")).toContainText(
      "Too many recovery requests",
    );
  });

  test("handles temporary recovery service unavailability", async ({
    page,
  }) => {
    requestStatus = 503;

    await page.locator('input[name="email"]').fill(
      "recovery@example.com",
    );

    const responsePromise = page.waitForResponse((response) =>
      response.url().endsWith(
        "/api/account/password-reset/request",
      ),
    );

    await page.locator('form button[type="submit"]').click();
    await responsePromise;

    await expect(page.getByRole("alert")).toContainText(
      "temporarily unavailable",
    );
  });

  test("prevents repeated submissions while a request is pending", async ({
    page,
  }) => {
    requestDelayMs = 700;

    await page.locator('input[name="email"]').fill(
      "recovery@example.com",
    );

    const submit = page.locator('form button[type="submit"]');

    const responsePromise = page.waitForResponse((response) =>
      response.url().endsWith(
        "/api/account/password-reset/request",
      ),
    );

    await submit.click();
    await expect(submit).toBeDisabled();
    await responsePromise;

    expect(requestCount).toBe(1);
  });
});

test.describe("Reset password - browser acceptance", () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(
      `/account/reset-password#requestId=${requestId}&token=${token}`,
    );

    await expect(
      page.getByRole("heading", {
        name: "Reset your password",
      }),
    ).toBeVisible();
  });

  test("captures verification credentials without retaining them in the URL", async ({
    page,
  }) => {
    await expect(
      page.locator('input[name="newPassword"]'),
    ).toBeVisible();

    expect(page.url()).not.toContain(token);
    expect(page.url()).not.toContain(requestId);

    await expect(
      page.locator('input[name="confirmNewPassword"]'),
    ).toBeVisible();
  });

  test("shows an unavailable screen without valid verification credentials", async ({
    page,
  }) => {
    await page.goto("/account/reset-password");

    await expect(
      page.getByRole("heading", {
        name: "Recovery link unavailable",
      }),
    ).toBeVisible();

    await expect(
      page.getByRole("link", {
        name: "Request a new recovery link",
      }),
    ).toBeVisible();

    expect(confirmationCount).toBe(0);
  });

  test("enforces password requirements and matching confirmation", async ({
    page,
  }) => {
    const newPassword = page.locator('input[name="newPassword"]');
    const confirmPassword = page.locator(
      'input[name="confirmNewPassword"]',
    );
    const submit = page.getByRole("button", {
      name: "Reset password",
    });

    await expect(
      page.getByRole("group", {
        name: "Password requirements",
      }),
    ).toBeVisible();

    await newPassword.fill("x");
    await expect(submit).toBeDisabled();

    await newPassword.fill(password);
    await confirmPassword.fill("DifferentRecoveryPassword!2026");

    await expect(submit).toBeDisabled();

    await confirmPassword.fill(password);
    await expect(submit).toBeEnabled();
  });

  test("reveals and conceals both password fields independently", async ({
    page,
  }) => {
    const newPassword = page.locator('input[name="newPassword"]');
    const confirmPassword = page.locator(
      'input[name="confirmNewPassword"]',
    );

    await expect(newPassword).toHaveAttribute("type", "password");
    await expect(confirmPassword).toHaveAttribute("type", "password");

    await page.getByRole("button", {
      name: "Show new password",
    }).click();

    await expect(newPassword).toHaveAttribute("type", "text");

    await page.getByRole("button", {
      name: "Hide new password",
    }).click();

    await expect(newPassword).toHaveAttribute("type", "password");

    await page.getByRole("button", {
      name: "Show confirmation password",
    }).click();

    await expect(confirmPassword).toHaveAttribute("type", "text");

    await page.getByRole("button", {
      name: "Hide confirmation password",
    }).click();

    await expect(confirmPassword).toHaveAttribute("type", "password");
  });

  test("submits valid credentials with CSRF protection and completes recovery", async ({
    page,
  }) => {
    await page.locator('input[name="newPassword"]').fill(password);
    await page.locator('input[name="confirmNewPassword"]').fill(password);

    const responsePromise = page.waitForResponse((response) =>
      response.url().endsWith(
        "/api/account/password-reset/confirm",
      ),
    );

    await page.getByRole("button", {
      name: "Reset password",
    }).click();

    const response = await responsePromise;

    expect(response.status()).toBe(200);
    expect(confirmationCount).toBe(1);

    expect(confirmationBody).toEqual({
      requestId,
      token,
      newPassword: password,
      confirmNewPassword: password,
    });

    expect(confirmationHeaders["x-csrf-token"]).toBe(
      "synthetic-csrf-token",
    );

    await expect(
      page.getByRole("heading", {
        name: "Password reset successfully",
      }),
    ).toBeVisible();

    await expect(
      page.getByRole("link", {
        name: "Sign in",
      }),
    ).toBeVisible();

    expect(page.url()).not.toContain(token);
  });

  test("displays a safe message for invalid or expired credentials", async ({
    page,
  }) => {
    confirmationStatus = 400;

    await page.locator('input[name="newPassword"]').fill(password);
    await page.locator('input[name="confirmNewPassword"]').fill(password);

    const responsePromise = page.waitForResponse((response) =>
      response.url().endsWith(
        "/api/account/password-reset/confirm",
      ),
    );

    await page.getByRole("button", {
      name: "Reset password",
    }).click();

    await responsePromise;

    await expect(page.getByRole("alert")).toContainText(
      "invalid or expired",
    );

    await expect(
      page.locator('input[name="newPassword"]'),
    ).toHaveValue("");

    await expect(
      page.locator('input[name="confirmNewPassword"]'),
    ).toHaveValue("");
  });

  test("handles excessive verification attempts safely", async ({
    page,
  }) => {
    confirmationStatus = 429;

    await page.locator('input[name="newPassword"]').fill(password);
    await page.locator('input[name="confirmNewPassword"]').fill(password);

    const responsePromise = page.waitForResponse((response) =>
      response.url().endsWith(
        "/api/account/password-reset/confirm",
      ),
    );

    await page.getByRole("button", {
      name: "Reset password",
    }).click();

    await responsePromise;

    await expect(page.getByRole("alert")).toContainText(
      "Too many verification attempts",
    );
  });

  test("prevents duplicate confirmation submissions", async ({
    page,
  }) => {
    confirmationDelayMs = 700;

    await page.locator('input[name="newPassword"]').fill(password);
    await page.locator('input[name="confirmNewPassword"]').fill(password);

    const submit = page.getByRole("button", {
      name: "Reset password",
    });

    const responsePromise = page.waitForResponse((response) =>
      response.url().endsWith(
        "/api/account/password-reset/confirm",
      ),
    );

    await submit.click();
    await expect(submit).toBeDisabled();

    await responsePromise;

    expect(confirmationCount).toBe(1);
  });

  test("cancels recovery and returns to the forgot password page", async ({
    page,
  }) => {
    await page.locator('input[name="newPassword"]').fill(password);

    await page.getByRole("button", {
      name: "Cancel",
    }).click();

    await expect(page).toHaveURL(/\/forgot-password$/);

    await expect(
      page.getByRole("heading", {
        name: "Forgot your password?",
      }),
    ).toBeVisible();

    expect(page.url()).not.toContain(token);
  });
});