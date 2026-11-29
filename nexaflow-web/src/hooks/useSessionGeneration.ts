import { useSyncExternalStore } from "react";

import {
  captureSessionGeneration,
  subscribeToSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

export default function useSessionGeneration(): number {
  return useSyncExternalStore(
    subscribeToSessionGeneration,
    captureSessionGeneration,
    captureSessionGeneration,
  );
}
