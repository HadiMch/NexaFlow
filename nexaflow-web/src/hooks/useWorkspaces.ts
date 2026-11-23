import { useEffect, useState } from "react";

import { useAuth } from "../context/AuthContext";
import { workspaceService, type Workspace } from "../services/workspaceService";
import { isValidWorkspaceName } from "../components/workspaces/workspaceName";

export default function useWorkspaces() {
  const { refreshSession } = useAuth();

  const [workspaces, setWorkspaces] = useState<Workspace[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  useEffect(() => {
    let active = true;

    workspaceService
      .getAll()
      .then((items) => {
        if (active) {
          setWorkspaces(items);
          setError("");
        }
      })
      .catch(() => {
        if (active) {
          setError("Unable to load workspaces.");
        }
      })
      .finally(() => {
        if (active) {
          setLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, []);

  async function reloadWorkspaces(): Promise<boolean> {
    setLoading(true);
    setError("");

    try {
      setWorkspaces(await workspaceService.getAll());
      return true;
    } catch {
      setError("Unable to load workspaces.");
      return false;
    } finally {
      setLoading(false);
    }
  }

  async function synchronizeAfterMutation(): Promise<boolean> {
    let sessionRefreshed = true;

    try {
      await refreshSession();
    } catch {
      sessionRefreshed = false;
    }

    const workspacesReloaded = await reloadWorkspaces();

    return sessionRefreshed && workspacesReloaded;
  }

  async function createWorkspace(name: string): Promise<boolean> {
    if (saving) {
      return false;
    }

    if (!isValidWorkspaceName(name)) {
      setError("Workspace name must contain 1-120 characters.");
      return false;
    }

    setSaving(true);
    setError("");
    setSuccess("");

    try {
      try {
        await workspaceService.create(name.trim());
      } catch {
        setError("Unable to create workspace.");
        return false;
      }

      const synchronized = await synchronizeAfterMutation();

      setSuccess(
        synchronized
          ? "Workspace created successfully."
          : "Workspace created successfully, but synchronization needs attention.",
      );

      if (!synchronized) {
        setError(
          "The workspace was created, but session or list synchronization failed. Refresh the page before making another change.",
        );
      }

      return true;
    } finally {
      setSaving(false);
    }
  }

  async function renameWorkspace(
    workspaceId: string,
    name: string,
  ): Promise<boolean> {
    if (saving) {
      return false;
    }

    if (!isValidWorkspaceName(name)) {
      setError("Workspace name must contain 1-120 characters.");
      return false;
    }

    setSaving(true);
    setError("");
    setSuccess("");

    try {
      try {
        await workspaceService.rename(workspaceId, name.trim());
      } catch {
        setError("Unable to rename workspace.");
        return false;
      }

      const synchronized = await synchronizeAfterMutation();

      setSuccess(
        synchronized
          ? "Workspace renamed successfully."
          : "Workspace renamed successfully, but synchronization needs attention.",
      );

      if (!synchronized) {
        setError(
          "The workspace was renamed, but session or list synchronization failed. Refresh the page before making another change.",
        );
      }

      return true;
    } finally {
      setSaving(false);
    }
  }

  function clearError() {
    setError("");
  }

  return {
    workspaces,
    loading,
    saving,
    error,
    success,
    reloadWorkspaces,
    createWorkspace,
    renameWorkspace,
    clearError,
  };
}
