import useRegistrationOperation from "./useRegistrationOperation";

import {
  accountRegistrationService,
} from "../services/accountRegistrationService";

import {
  isValidRegistrationEmail,
} from "../utils/accountRegistrationValidation";

export default function useRegistrationResend() {
  const operation = useRegistrationOperation(
    "resend",
    accountRegistrationService.resend,
  );

  async function submit(email: string): Promise<boolean> {
    if (!isValidRegistrationEmail(email)) {
      return false;
    }

    return operation.submit({
      email: email.trim(),
    });
  }

  return {
    ...operation,
    submit,
  };
}
