import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { workspaceOwnershipTransferService as service } from "../workspaceOwnershipTransferService";

vi.mock("../api", () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

describe("ownership transfer mutation failures", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it.each(["issue", "accept", "decline", "cancel"])(
    "never retries a failed %s mutation",
    async (operation) => {
      const error = new Error("Request failed");

      vi.mocked(api.post).mockRejectedValue(error);

      const execute = () => {
        switch (operation) {
          case "issue":
            return service.issue("workspace", "recipient", "password");

          case "accept":
            return service.accept("transfer", "password");

          case "decline":
            return service.decline("transfer");

          default:
            return service.cancel("workspace", "transfer");
        }
      };

      await expect(execute()).rejects.toBe(error);

      expect(api.post).toHaveBeenCalledOnce();
    },
  );
});
