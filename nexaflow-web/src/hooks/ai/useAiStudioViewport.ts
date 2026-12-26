import { useLayoutEffect } from "react";

export function useAiStudioViewport() {
  useLayoutEffect(() => {
    const studio = document.querySelector<HTMLElement>(
      ".nf-ai-studio",
    );

    if (!studio) return;

    const footer = document.querySelector("footer");

    let frame = 0;

    const update = () => {
      window.cancelAnimationFrame(frame);

      frame = window.requestAnimationFrame(() => {
        const bounds = studio.getBoundingClientRect();

        const footerHeight =
          footer?.getBoundingClientRect().height ?? 0;

        const parent = studio.parentElement;

        const bottomPadding = parent
          ? Number.parseFloat(
              getComputedStyle(parent).paddingBottom,
            ) || 0
          : 0;

        const available =
          window.innerHeight -
          (bounds.top + window.scrollY) -
          footerHeight -
          bottomPadding -
          2;

        studio.style.setProperty(
          "--nf-ai-available-height",
          `${Math.max(320, Math.floor(available))}px`,
        );
      });
    };

    const observer = new ResizeObserver(update);

    if (studio.parentElement) {
      observer.observe(studio.parentElement);
    }

    if (footer) {
      observer.observe(footer);
    }

    window.addEventListener("resize", update);
    window.visualViewport?.addEventListener("resize", update);

    update();

    return () => {
      observer.disconnect();
      window.cancelAnimationFrame(frame);
      window.removeEventListener("resize", update);
      window.visualViewport?.removeEventListener("resize", update);

      studio.style.removeProperty("--nf-ai-available-height");
    };
  }, []);
}
