import axios from "axios";
import { registerApiInterceptors } from "./apiSecurity/apiInterceptors";

export { clearCsrfToken } from "./apiSecurity/csrfService";
export { onSessionExpired } from "./apiSecurity/sessionEvents";
export { StaleWorkspaceRequestError } from "./apiSecurity/workspaceRequestGuard";

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL?.trim() || "/api",
  withCredentials: true,
  headers: {
    "Content-Type": "application/json",
  },
  timeout: 10000,
});

registerApiInterceptors(api);

export default api;
