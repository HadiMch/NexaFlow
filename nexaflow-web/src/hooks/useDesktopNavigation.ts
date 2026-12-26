import { useSyncExternalStore } from "react";

const QUERY = "(min-width: 1024px)";

function subscribe(listener: () => void): () => void {
  if (typeof window.matchMedia !== "function") {
    return () => {};
  }

  const media = window.matchMedia(QUERY);

  media.addEventListener("change", listener);

  return () => {
    media.removeEventListener("change", listener);
  };
}

function getSnapshot(): boolean {
  return typeof window.matchMedia === "function"
    ? window.matchMedia(QUERY).matches
    : window.innerWidth >= 1024;
}

export default function useDesktopNavigation(): boolean {
  return useSyncExternalStore(
    subscribe,
    getSnapshot,
    () => true,
  );
}
