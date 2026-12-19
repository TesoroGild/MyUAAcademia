import { useEffect, useState } from "react";

const matches = (query) =>
  typeof window !== "undefined" && typeof window.matchMedia === "function" && window.matchMedia(query).matches;

// Vrai quand la requête média correspond (ex. « (max-width: 639px) »), et suit les changements de taille.
// Sans matchMedia (jsdom), toujours faux : la vue ordinateur.
export const useMediaQuery = (query) => {
  const [isMatch, setIsMatch] = useState(() => matches(query));

  useEffect(() => {
    if (typeof window.matchMedia !== "function") return undefined;
    const mql = window.matchMedia(query);
    const onChange = () => setIsMatch(mql.matches);
    onChange();
    mql.addEventListener("change", onChange);
    return () => mql.removeEventListener("change", onChange);
  }, [query]);

  return isMatch;
};

// Téléphone : sous le point de rupture « sm » de Tailwind (640 px)
export const PHONE_QUERY = "(max-width: 639px)";
