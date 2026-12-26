import { getWorkspaceMembershipRevision } from "../utils/workspaceMembershipRevision";
import {
  captureOwnershipTransferScope,
  isOwnershipTransferScopeCurrent,
} from "../utils/ownershipTransferSessionScope";
import { useCallback, useEffect, useRef, useState } from "react";

import { useAuth } from "../context/AuthContext";
import { workspaceService, type Workspace } from "../services/workspaceService";
import { isValidWorkspaceName } from "../components/workspaces/workspaceName";

export default function useWorkspaces() {
  const { user, refreshSession } = useAuth();

  const listVersion = useRef(0);
  const membershipRevision = getWorkspaceMembershipRevision(user);
  const membershipRevisionRef = useRef(membershipRevision);
  const loadedMembershipRevision = useRef<string | null>(null);
  useEffect(() => {
    membershipRevisionRef.current = membershipRevision;
  }, [membershipRevision]);

  const pendingReload = useRef<{
    version: number;
    membershipRevision: string;
    scope: ReturnType<typeof captureOwnershipTransferScope>;
    promise: Promise<boolean>;
  } | null>(null);

  const [workspaces, setWorkspaces] = useState<Workspace[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const reloadWorkspaces = useCallback(async (): Promise<boolean> => {
    const revision = membershipRevisionRef.current;
    const pending = pendingReload.current;

    if (
      pending &&
      pending.version === listVersion.current &&
      pending.membershipRevision === revision &&
      isOwnershipTransferScopeCurrent(pending.scope)
    ) {
      return pending.promise;
    }

    const version = ++listVersion.current;
    const scope = captureOwnershipTransferScope();

    function isCurrent() {
      return (
        version === listVersion.current &&
        membershipRevisionRef.current === revision &&
        isOwnershipTransferScopeCurrent(scope)
      );
    }

    if (loadedMembershipRevision.current !== revision) {
      setLoading(true);
    }

    setError("");

    const request = (async () => {
      try {
        const items = await workspaceService.getAll();

        if (!isCurrent()) return false;

        setWorkspaces(items);
        loadedMembershipRevision.current = revision;
        return true;
      } catch {
        if (isCurrent()) {
          if (loadedMembershipRevision.current !== revision) {
            setWorkspaces([]);
            loadedMembershipRevision.current = null;
          }

          setError("Unable to load workspaces.");
        }

        return false;
      } finally {
        if (isCurrent()) {
          setLoading(false);
        }
      }
    })();

    pendingReload.current = {
      version,
      membershipRevision: revision,
      scope,
      promise: request,
    };

    try {
      return await request;
    } finally {
      if (pendingReload.current?.promise === request) {
        pendingReload.current = null;
      }
    }
  }, []);

  useEffect(() => {
    void reloadWorkspaces();
  }, [membershipRevision, reloadWorkspaces]);

  function invalidateWorkspaceReload() {
    listVersion.current += 1;
    pendingReload.current = null;
  }
  async function synchronizeAfterMutation(): Promise<boolean> {
    invalidateWorkspaceReload();
    let sessionRefreshed = true;

    let refreshedMembershipRevision: string | null = null;

    try {
      const refreshedUser = await refreshSession({ preserveView: true });

      if (refreshedUser) {
        refreshedMembershipRevision =
          getWorkspaceMembershipRevision(refreshedUser);
      }
    } catch {
      sessionRefreshed = false;
    }

    if (refreshedMembershipRevision !== null) {
      membershipRevisionRef.current = refreshedMembershipRevision;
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

    invalidateWorkspaceReload();

    const refreshedUser = await refreshSession({ preserveView: true });

    if (!isOwnershipTransferScopeCurrent(scope)) {
      throw new Error("Authentication changed during synchronization.");
    }

    if (refreshedUser) {
      membershipRevisionRef.current =
        getWorkspaceMembershipRevision(refreshedUser);
    }

    const synchronized = await reloadWorkspaces();

    if (!synchronized) {
      throw new Error("Workspace synchronization failed.");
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
    synchronizeOwnership,
    createWorkspace,
    renameWorkspace,
    requestWorkspaceDeletion,
    restoreWorkspace,
    clearError,
  };
}
