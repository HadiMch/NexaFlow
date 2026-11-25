import { useRef, useState } from "react";
import axios from "axios";

import { accountService } from "../services/accountService";
import { validatePasswordChange } from "../utils/passwordValidation";
import { getPasswordChangeError } from "../utils/passwordChangeErrors";

export default function useAccountPassword() {
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmNewPassword, setConfirmNewPassword] = useState("");

  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  const savingRef = useRef(false);

  const validation = validatePasswordChange({
    currentPassword,
    newPassword,
    confirmNewPassword,
  });

  const hasPasswordInput = Boolean(
    currentPassword || newPassword || confirmNewPassword,
  );

  function clearPasswords() {
    setCurrentPassword("");
    setNewPassword("");
    setConfirmNewPassword("");
  }

  function reset() {
    if (savingRef.current) return;

    clearPasswords();
    setError("");
  }

  async function changePassword(): Promise<void> {
    if (savingRef.current || !validation.isValid) return;

    savingRef.current = true;

    setSaving(true);
    setError("");

    try {
      await accountService.changePassword({
        currentPassword,
        newPassword,
        confirmNewPassword,
      });

      clearPasswords();
    } catch (requestError) {
      if (axios.isCancel(requestError)) {
        return;
      }

      setError(getPasswordChangeError(requestError));
      setCurrentPassword("");
    } finally {
      savingRef.current = false;
      setSaving(false);
    }
  }

  return {
    currentPassword,
    setCurrentPassword,
    newPassword,
    setNewPassword,
    confirmNewPassword,
    setConfirmNewPassword,
    saving,
    error,
    validation,
    hasPasswordInput,
    reset,
    changePassword,
  };
}
