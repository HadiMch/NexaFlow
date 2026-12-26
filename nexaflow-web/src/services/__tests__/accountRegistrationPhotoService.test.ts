import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { accountRegistrationService } from "../accountRegistrationService";

vi.mock("../api", () => ({
  default: {
    post: vi.fn(),
  },
}));

const post = vi.mocked(api.post);

const request = {
  email: " person@example.com ",
  displayName: " Example User ",
  password: " StrongPassword123! ",
  confirmPassword: " StrongPassword123! ",
  workspaceName: "",
};

describe("Registration profile photo submission", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    post.mockResolvedValue({
      data: { message: "Accepted" },
    });
  });

  it("submits a photo using multipart registration", async () => {
    const photo = new File(["image"], "profile-photo.jpg", {
      type: "image/jpeg",
    });

    const signal = new AbortController().signal;

    await accountRegistrationService.register({
      ...request,
      profilePhoto: photo,
    }, signal);

    expect(post).toHaveBeenCalledTimes(1);

    const [endpoint, body, config] = post.mock.calls[0];

    expect(endpoint).toBe("/auth/register/with-photo");
    expect(body).toBeInstanceOf(FormData);

    const form = body as FormData;

    expect(form.get("email")).toBe("person@example.com");
    expect(form.get("displayName")).toBe("Example User");
    expect(form.get("password")).toBe(request.password);
    expect(form.get("confirmPassword")).toBe(request.confirmPassword);
    expect(form.get("workspaceName")).toBe("");

    expect(form.get("photo")).toBeInstanceOf(File);
    expect((form.get("photo") as File).name)
      .toBe("profile-photo.jpg");

    expect(config?.signal).toBe(signal);
    expect(config?.timeout).toBe(60_000);
    expect(config?.headers?.["Content-Type"]).toBeUndefined();
  });

  it("uses JSON when the optional photo is omitted", async () => {
    const signal = new AbortController().signal;

    await accountRegistrationService.register({
      ...request,
      profilePhoto: null,
    }, signal);

    expect(post).toHaveBeenCalledExactlyOnceWith(
      "/auth/register",
      {
        email: "person@example.com",
        displayName: "Example User",
        password: request.password,
        confirmPassword: request.confirmPassword,
        workspaceName: "",
      },
      { signal },
    );
  });
});
