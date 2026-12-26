import { useCallback, useEffect, useRef, useState } from "react";
import type { RememberedAccountSession } from "../services/authService";
import { rememberedSessionService } from "../services/rememberedSessionService";

export default function useRememberedAccounts() {
  const [accounts, setAccounts] =
    useState<RememberedAccountSession[]>([]);

  const [loading, setLoading] = useState(false);
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const generation = useRef(0);
  const pending = useRef(false);

  const clear = useCallback(() => {
    generation.current += 1;
    pending.current = false;
    setAccounts([]);
    setLoading(false);
    setLoaded(false);
    setError(null);
  }, []);

  useEffect(() => {
    return () => {
      generation.current += 1;
      pending.current = false;
    };
  }, []);

  const load = useCallback(async () => {
    if (pending.current) return;

    pending.current = true;
    const id = ++generation.current;

    setLoading(true);
    setLoaded(false);
    setError(null);
    setAccounts([]);

    try {
      const result = await rememberedSessionService.list();

      if (generation.current !== id) return;

      setAccounts(result);
      setLoaded(true);
    } catch {
      if (generation.current !== id) return;

      setError("Unable to retrieve remembered accounts. Please try again.");
    } finally {
      if (generation.current === id) {
        pending.current = false;
        setLoading(false);
      }
    }
  }, []);

  return {
    accounts,
    loading,
    loaded,
    error,
    load,
    clear,
  };
}
