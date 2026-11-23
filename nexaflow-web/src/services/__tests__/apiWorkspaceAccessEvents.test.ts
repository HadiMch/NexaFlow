import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError } from "axios";
import type { AxiosAdapter, InternalAxiosRequestConfig } from "axios";

import api from "../api";
import {
onSessionExpired,
resetSessionExpiration,
} from "../apiSecurity/sessionEvents";
import { onWorkspaceAccessDenied } from "../apiSecurity/workspaceAccessEvents";
import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";

function forbidden(config: InternalAxiosRequestConfig): AxiosError {
return new AxiosError(
"Forbidden",
"ERR_BAD_RESPONSE",
config,
undefined,
{
data: { message: "Workspace access denied." },
status: 403,
statusText: "Forbidden",
headers: {},
config,
},
);
}

describe("Workspace access notifications", () => {
let harness: ApiTestHarness;

beforeEach(() => {
resetSessionExpiration();
harness = createApiTestHarness();
});

afterEach(() => {
harness.restore();
});

it("notifies without expiring authentication or retrying DELETE", async () => {
const workspaceListener = vi.fn();
const sessionListener = vi.fn();

const unsubscribeWorkspace =
onWorkspaceAccessDenied(workspaceListener);
const unsubscribeSession =
onSessionExpired(sessionListener);

let attempts = 0;

const adapter: AxiosAdapter = async (config) => {
if (config.url === "/customers/7") {
attempts += 1;
throw forbidden(config);
}

return harness.adapter(config);
};

api.defaults.adapter = adapter;

try {
await expect(
api.delete("/customers/7"),
).rejects.toMatchObject({
response: { status: 403 },
});

expect(attempts).toBe(1);
expect(workspaceListener).toHaveBeenCalledOnce();
expect(sessionListener).not.toHaveBeenCalled();

await expect(api.get("/customers")).resolves.toMatchObject({
status: 200,
});
} finally {
unsubscribeWorkspace();
unsubscribeSession();
}
});

it("does not notify an unsubscribed listener", async () => {
const listener = vi.fn();
const unsubscribe = onWorkspaceAccessDenied(listener);

unsubscribe();

api.defaults.adapter = async (config) => {
if (config.url === "/products") {
throw forbidden(config);
}

return harness.adapter(config);
};

await expect(api.get("/products")).rejects.toMatchObject({
response: { status: 403 },
});

expect(listener).not.toHaveBeenCalled();
});
});
