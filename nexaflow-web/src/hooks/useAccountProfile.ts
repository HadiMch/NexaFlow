import { useEffect, useRef, useState } from "react";
import axios from "axios";

import { accountService } from "../services/accountService";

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

    const firstName = request.firstName.trim();
    const lastName = request.lastName.trim();

    setError("");
    setSuccess("");

    if (
      !firstName ||
      !lastName ||
      firstName.length > 100 ||
      lastName.length > 100 ||
      containsControlCharacters(firstName) ||
      containsControlCharacters(lastName)
    ) {
      setError("Valid first and last names are required.");
      return false;
    }

    savingRef.current = true;
    setSaving(true);

    const id = ++operationId.current;

    try {
      const result = await accountService.updateProfile({
        firstName,
        lastName,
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

  return {
    profile,
    loading,
    saving,
    error,
    success,
    reloadProfile,
    updateProfile,
  };
}
