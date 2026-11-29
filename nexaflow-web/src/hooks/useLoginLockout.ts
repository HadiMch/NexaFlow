import { useCallback, useEffect, useState } from "react";

export default function useLoginLockout() {
  const [remainingSeconds, setRemainingSeconds] = useState(0);

  const startLockout = useCallback((seconds: number) => {
    const duration =
      Number.isFinite(seconds) && seconds > 0
        ? Math.min(86400, Math.ceil(seconds))
        : 900;

    setRemainingSeconds(duration);
  }, []);

  useEffect(() => {
    if (remainingSeconds <= 0) return;

    const interval = window.setInterval(() => {
      setRemainingSeconds((current) => Math.max(0, current - 1));
    }, 1000);

    return () => window.clearInterval(interval);
  }, [remainingSeconds]);

  return {
    remainingSeconds,
    isLockedOut: remainingSeconds > 0,
    startLockout,
  };
}
