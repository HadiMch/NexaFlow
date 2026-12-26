import api from "./api";

export async function saveWorkspacePreference(
  workspaceId: string,
): Promise<void> {
  await api.put(
    `/workspaces/preference/${encodeURIComponent(workspaceId)}`,
  );
}