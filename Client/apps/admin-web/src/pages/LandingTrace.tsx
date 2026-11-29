import { useEffect, useRef } from "react";

// The trace starts at the door handle and follows the page layout to the first handover step.
export function LandingTrace() {
  const trace = useRef<SVGSVGElement>(null);
  const inkRef = useRef<SVGPathElement>(null);
  const haloRef = useRef<SVGPathElement>(null);
  const markerRef = useRef<SVGCircleElement>(null);

  useEffect(() => {
    const opening = trace.current?.parentElement;
    const photo = opening?.querySelector<HTMLImageElement>("#corridor");
    const hero = opening?.querySelector<HTMLElement>(".hero");
    const firstStep = opening?.querySelector<HTMLElement>(".step-number");
    const ink = inkRef.current,
      halo = haloRef.current,
      marker = markerRef.current;
    if (!opening || !photo || !hero || !firstStep || !ink || !halo || !marker) return;
    const motion = window.matchMedia("(prefers-reduced-motion: reduce)");
    const compact = window.matchMedia("(max-width: 1000px)");
    let mounted = true;
    let length = 0;
    let intro: Animation | undefined;
    let boundsFrame = 0,
      scrollFrame = 0;

    const placeMarker = () => {
      scrollFrame = 0;
      marker.style.display = motion.matches ? "none" : "";
      if (!length || motion.matches) return;
      const top = opening.getBoundingClientRect().top;
      const progress = Math.min(
        1,
        Math.max(0, (36 - top) / Math.max(1, opening.offsetHeight - window.innerHeight * 0.4)),
      );
      const point = ink.getPointAtLength(length * progress);
      marker.setAttribute("cx", String(point.x));
      marker.setAttribute("cy", String(point.y));
    };

    const update = () => {
      boundsFrame = 0;
      const bounds = opening.getBoundingClientRect();
      const image = photo.getBoundingClientRect();
      if (!image.width) return;
      const x = image.left - bounds.left + image.width * 0.331;
      const y = image.top - bounds.top + image.height * 0.552;
      const heroBottom = hero.getBoundingClientRect().bottom - bounds.top;
      const right = bounds.width * 0.942;
      const dx = right - x,
        h = image.height;
      const path = [
        "M",
        x,
        y,
        "C",
        x + dx * 0.04,
        y + h * 0.13,
        x + dx * 0.29,
        y + h * 0.12,
        x + dx * 0.52,
        y + h * 0.215,
      ];
      if (compact.matches) {
        path.push("S", right - 5, heroBottom - 28, right, heroBottom - 7);
      } else {
        const step = firstStep.getBoundingClientRect();
        const sx = step.left - bounds.left + step.width / 2;
        const sy = step.top - bounds.top + step.height / 2;
        const turn = sy - 47;
        path.push(
          "S",
          right,
          heroBottom - 56,
          right,
          heroBottom + 6,
          "L",
          right,
          turn - 31,
          "Q",
          right,
          turn,
          right - 45,
          turn,
          "L",
          sx + 48,
          turn,
          "Q",
          sx,
          turn,
          sx,
          sy,
        );
      }
      const d = path.join(" ");
      ink.setAttribute("d", d);
      halo.setAttribute("d", d);
      length = ink.getTotalLength();
      if (motion.matches) intro?.cancel();
      else if (!intro && typeof ink.animate === "function") {
        intro = ink.animate(
          [
            { strokeDasharray: String(length), strokeDashoffset: String(length) },
            { strokeDasharray: String(length), strokeDashoffset: "0" },
          ],
          { duration: 1150, easing: "ease-out" },
        );
      }
      placeMarker();
    };

    const refresh = () => {
      if (mounted && !boundsFrame) boundsFrame = window.requestAnimationFrame(update);
    };
    const scroll = () => {
      if (!scrollFrame) scrollFrame = window.requestAnimationFrame(placeMarker);
    };
    const observer = new ResizeObserver(refresh);
    observer.observe(opening);
    document.fonts.ready.then(refresh);
    window.addEventListener("scroll", scroll, { passive: true });
    motion.addEventListener("change", refresh);
    compact.addEventListener("change", refresh);
    refresh();
    return () => {
      mounted = false;
      observer.disconnect();
      window.removeEventListener("scroll", scroll);
      motion.removeEventListener("change", refresh);
      compact.removeEventListener("change", refresh);
      window.cancelAnimationFrame(boundsFrame);
      window.cancelAnimationFrame(scrollFrame);
      intro?.cancel();
    };
  }, []);

  return (
    <svg ref={trace} className="trace" aria-hidden="true">
      <path className="trace-halo" ref={haloRef} />
      <path className="trace-ink" ref={inkRef} />
      <circle ref={markerRef} r="4.5" fill="white" stroke="#2054b6" strokeWidth="2" />
    </svg>
  );
}
