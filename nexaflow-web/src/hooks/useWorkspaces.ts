import { getWorkspaceMembershipRevision } from "../utils/workspaceMembershipRevision";
import {
  captureOwnershipTransferScope,
  isOwnershipTransferScopeCurrent,
} from "../utils/ownershipTransferSessionScope";
import { useEffect, useRef, useState } from "react";

import { useAuth } from "../context/AuthContext";
import { workspaceService, type Workspace } from "../services/workspaceService";
import { isValidWorkspaceName } from "../components/workspaces/workspaceName";

export default function useWorkspaces() {
  const { user, refreshSession } = useAuth();

  const listVersion = useRef(0);
  const membershipRevision = getWorkspaceMembershipRevision(user);

  const [workspaces, setWorkspaces] = useState<Workspace[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  useEffect(() => {
    let active = true;
    const version = ++listVersion.current;
    const scope = captureOwnershipTransferScope();

    function isCurrent() {
      return (
        active &&
        version === listVersion.current &&
        isOwnershipTransferScopeCurrent(scope)
      );
    }

    workspaceService.getAll()
      .then((items) => {
        if (isCurrent()) {
          setWorkspaces(items);
          setError("");
        }
      })
      .catch(() => {
        if (isCurrent()) {
          setWorkspaces([]);
          setError("Unable to load workspaces.");
        }
      })
      .finally(() => {
        if (isCurrent()) {
          setLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, [membershipRevision]);

  async function reloadWorkspaces(): Promise<boolean> {
    const version = ++listVersion.current;
    const scope = captureOwnershipTransferScope();

    function isCurrent() {
      return (
        version === listVersion.current &&
        isOwnershipTransferScopeCurrent(scope)
      );
    }

    setLoading(true);
    setError("");

    try {
      const items = await workspaceService.getAll();

      if (!isCurrent()) return false;

      setWorkspaces(items);
      return true;
    } catch {
      if (isCurrent()) {
        setError("Unable to load workspaces.");
      }

      return false;
    } finally {
      if (isCurrent()) {
        setLoading(false);
      }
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

  async function runLifecycleMutation(
    action: () => Promise<unknown>,
    successMessage: string,
    failureMessage: string,
  ): Promise<boolean> {
    if (saving) return false;

    setSaving(true);
    setError("");
    setSuccess("");

    try {
      try {
        await action();
      } catch {
        setError(failureMessage);
        return false;
      }

      const synchronized = await synchronizeAfterMutation();

      setSuccess(successMessage);

      if (!synchronized) {
        setError(
          "The workspace change succeeded, but session or list synchronization failed. Refresh the page before making another change.",
        );
      }

      return true;
    } finally {
      setSaving(false);
    }
  }

  async function requestWorkspaceDeletion(
    workspaceId: string,
  ): Promise<boolean> {
    return runLifecycleMutation(
      () => workspaceService.requestDeletion(workspaceId),
      "Workspace deletion requested. You can restore it during the recovery period.",
      "Unable to request workspace deletion.",
    );
  }

  async function restoreWorkspace(
    workspaceId: string,
  ): Promise<boolean> {
    return runLifecycleMutation(
      () => workspaceService.restore(workspaceId),
      "Workspace restored successfully.",
      "Unable to restore workspace. The recovery period may have expired.",
    );
  }
  async function synchronizeOwnership(): Promise<void> {
    const scope = captureOwnershipTransferScope();

    await refreshSession({ preserveView: true });

    if (!isOwnershipTransferScopeCurrent(scope)) {
      throw new Error("Authentication changed during synchronization.");
    }

    const version = ++listVersion.current;
    const items = await workspaceService.getAll();

    if (!isOwnershipTransferScopeCurrent(scope)) {
      throw new Error("Authentication changed during synchronization.");
    }

    if (version !== listVersion.current) {
      throw new Error("Workspace synchronization was superseded.");
    }

    setWorkspaces(items);
    setLoading(false);
    setError("");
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
    synchronizeOwnership,
    createWorkspace,
    renameWorkspace,
    requestWorkspaceDeletion,
    restoreWorkspace,
    clearError,
  };
}
