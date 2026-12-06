import { useEffect, useMemo, useState, type ReactNode } from "react";
import { ThemeContext, loadPreferences, savePreferences, type Accent, type ThemePreference } from "./theme";

const darkQuery = "(prefers-color-scheme: dark)";

// Aplica tema e cor de destaque como atributos no <html>; "system" segue o sistema operacional
export function ThemeProvider({ children }: { children: ReactNode }) {
  const initial = loadPreferences();
  const [theme, setTheme] = useState<ThemePreference>(initial.theme);
  const [accent, setAccent] = useState<Accent>(initial.accent);
  const [systemDark, setSystemDark] = useState(() => window.matchMedia(darkQuery).matches);

  useEffect(() => {
    const media = window.matchMedia(darkQuery);
    const onChange = (e: MediaQueryListEvent) => setSystemDark(e.matches);
    media.addEventListener("change", onChange);
    return () => media.removeEventListener("change", onChange);
  }, []);

  const resolvedTheme = theme === "system" ? (systemDark ? "dark" : "light") : theme;

  useEffect(() => {
    document.documentElement.dataset.theme = resolvedTheme;
    document.documentElement.dataset.accent = accent;
    savePreferences(theme, accent);
  }, [theme, resolvedTheme, accent]);

  const value = useMemo(() => ({ theme, resolvedTheme, accent, setTheme, setAccent }), [theme, resolvedTheme, accent]);
  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}
