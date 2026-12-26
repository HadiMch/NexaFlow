import { useEffect, useState } from "react";
import { aiConversationService } from "../../services/aiConversationService";

type AiConversationAvailability =
  | "loading"
  | "available"
  | "disabled"
  | "unavailable";

interface AiCapabilityState {
  availability: AiConversationAvailability;
  streaming: boolean;
  businessContext: boolean;
}

export function useAiConversationCapabilities() {
  const [state, setState] = useState<AiCapabilityState>({
    availability: "loading",
    streaming: false,
            businessContext: false,
  });

  useEffect(() => {
    const controller = new AbortController();

    void aiConversationService
      .capabilities(controller.signal)
      .then((result) => {
        if (!controller.signal.aborted) {
          setState({
            availability: result.persistentConversations
              ? "available"
              : "disabled",
            streaming:
              result.persistentConversations &&
              result.streaming === true,
            businessContext:
              result.persistentConversations &&
              result.businessContext === true,
          });
        }
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setState({
            availability: "unavailable",
            streaming: false,
            businessContext: false,
          });
        }
      });

    return () => controller.abort();
  }, []);

  return state;
}
