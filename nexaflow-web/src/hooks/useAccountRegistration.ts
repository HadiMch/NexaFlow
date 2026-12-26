import useRegistrationOperation from "./useRegistrationOperation";

import {
  accountRegistrationService,
} from "../services/accountRegistrationService";

import {
  isValidRegistrationRequest,
} from "../utils/accountRegistrationValidation";

import type {
  RegisterAccountRequest,
} from "../types/accountRegistration";

export default function useAccountRegistration() {
  const operation = useRegistrationOperation(
    "register",
    accountRegistrationService.register,
  );

  async function submit(
    request: RegisterAccountRequest,
  ): Promise<boolean> {
    if (!isValidRegistrationRequest(request)) {
      return false;
    }

    return operation.submit(request);
  }

  return {
    ...operation,
    submit,
  };
}
