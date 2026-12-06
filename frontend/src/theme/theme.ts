import { createContext, useContext } from "react";

export type ThemePreference = "light" | "dark" | "system";
export type Accent = "indigo" | "petrol" | "plum" | "graphite";

export const ACCENTS: { value: Accent; label: string }[] = [
  { value: "indigo", label: "Índigo" },
  { value: "petrol", label: "Petróleo" },
  { value: "plum", label: "Ameixa" },
  { value: "graphite", label: "Grafite" },
];

export interface ThemeContextValue {
  theme: ThemePreference;
  resolvedTheme: "light" | "dark";
  accent: Accent;
  setTheme: (theme: ThemePreference) => void;
  setAccent: (accent: Accent) => void;
}

export const ThemeContext = createContext<ThemeContextValue | null>(null);

export function useTheme(): ThemeContextValue {
  const ctx = useContext(ThemeContext);
  if (!ctx) throw new Error("useTheme must be used inside <ThemeProvider>");
  return ctx;
}

// Preferências guardadas no navegador (só conveniência: se o armazenamento falhar, volta ao padrão)
const STORAGE_KEY = "finance.theme";

export function loadPreferences(): { theme: ThemePreference; accent: Accent } {
  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? "{}");
    return { theme: saved.theme ?? "system", accent: saved.accent ?? "indigo" };
  } catch {
    return { theme: "system", accent: "indigo" };
  }
}

export function savePreferences(theme: ThemePreference, accent: Accent): void {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ theme, accent }));
  } catch {
    // modo privado ou armazenamento bloqueado: ignora
  }
}
