import { useEffect, useRef, useState } from "react";
import axios from "axios";

import { accountService } from "../services/accountService";
import { accountProfilePhotoService } from "../services/accountProfilePhotoService";
import { getProfilePhotoError, validateProfilePhoto } from "../utils/accountProfilePhoto";

import type {
  AccountProfile,
  UpdateAccountProfileRequest,
} from "../types/account";

function containsControlCharacters(value: string): boolean {
  return Array.from(value).some((character) => {
    const code = character.charCodeAt(0);

    return code <= 31 || (code >= 127 && code <= 159);
  });
}

export default function useAccountProfile() {
  const [profile, setProfile] = useState<AccountProfile | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    if (!success) return;

    const timeout = window.setTimeout(() => {
      setSuccess("");
    }, 8000);

    return () => window.clearTimeout(timeout);
  }, [success]);

  const operationId = useRef(0);
  const savingRef = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    const id = ++operationId.current;

    async function loadProfile() {
      try {
        const result = await accountService.getProfile(controller.signal);

        if (operationId.current !== id) return;

        setProfile(result);
      } catch (error) {
        if (operationId.current !== id || axios.isCancel(error)) {
          return;
        }

        setError("Unable to load your account profile.");
      } finally {
        if (operationId.current === id) {
          setLoading(false);
        }
      }
    }

    void loadProfile();

    return () => {
      operationId.current += 1;
      controller.abort();
    };
  }, [revision]);

  function reloadProfile() {
    if (loading || savingRef.current) return;

    setLoading(true);
    setError("");
    setSuccess("");
    setRevision((current) => current + 1);
  }

  async function updateProfile(
    request: UpdateAccountProfileRequest,
  ): Promise<boolean> {
    if (loading || savingRef.current || !profile) {
      return false;
    }

    const firstName = request.firstName?.trim();
    const lastName = request.lastName?.trim();
    const displayName = request.displayName?.trim();

    setError("");
    setSuccess("");

    const validName = (value: string | undefined): boolean =>
      Boolean(value &&
        value.length <= 100 &&
        !containsControlCharacters(value));

    const updatesNames =
      firstName !== undefined || lastName !== undefined;

    if (
      (updatesNames &&
        (!validName(firstName) || !validName(lastName))) ||
      (displayName !== undefined && !validName(displayName)) ||
      (!updatesNames && displayName === undefined)
    ) {
      setError("Valid profile information is required.");
      return false;
    }

    savingRef.current = true;
    setSaving(true);

    const id = ++operationId.current;

    try {
      const result = await accountService.updateProfile({
        ...(firstName !== undefined ? { firstName } : {}),
        ...(lastName !== undefined ? { lastName } : {}),
        ...(displayName !== undefined ? { displayName } : {}),
      });

      if (operationId.current !== id) return false;

      setProfile(result);
      setSuccess("Your profile has been updated successfully.");

      return true;
    } catch (error) {
      if (operationId.current !== id || axios.isCancel(error)) {
        return false;
      }

      if (axios.isAxiosError(error) && error.response?.status === 409) {
        setError(
          "Your account was modified. Refresh your profile and try again.",
        );
      } else {
        setError("Unable to update your profile. Please try again.");
      }

      return false;
    } finally {
      savingRef.current = false;

      if (operationId.current === id) {
        setSaving(false);
      }
    }
  }

  async function updateProfilePhoto(
    file: File | null,
  ): Promise<boolean> {
    if (loading || savingRef.current || !profile) {
      return false;
    }

    setError("");
    setSuccess("");

    if (file) {
      const validationError = validateProfilePhoto(file);

      if (validationError) {
        setError(validationError);
        return false;
      }
    }

    savingRef.current = true;
    setSaving(true);

    const id = ++operationId.current;

    try {
      const result = file
        ? await accountProfilePhotoService.upload(file)
        : await accountProfilePhotoService.remove();

      if (operationId.current !== id) return false;

      if (result.id !== profile.id) {
        setError("The response belongs to a different account.");
        return false;
      }

      setProfile(result);
      setSuccess(
        file
          ? "Your profile photo has been updated."
          : "Your profile photo has been removed.",
      );

      return true;
    } catch (error) {
      if (operationId.current !== id || axios.isCancel(error)) {
        return false;
      }

      setError(getProfilePhotoError(error));
      return false;
    } finally {
      savingRef.current = false;

      if (operationId.current === id) {
        setSaving(false);
      }
    }
  }

  return {
    profile,
    loading,
    saving,
    error,
    success,
    reloadProfile,
    updateProfile,
    updateProfilePhoto,
  };
}
