import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import type { ThemeName } from "./types";

const STORAGE_KEY = "dtt-theme";

type ThemeContextValue = {
  theme: ThemeName;
  setTheme: (theme: ThemeName) => void;
};

const ThemeContext = createContext<ThemeContextValue | null>(null);

function readStoredTheme(): ThemeName {
  const stored = window.localStorage.getItem(STORAGE_KEY);
  return stored === "light" ? "light" : "dark";
}

export function ThemeProvider({
  children,
  initialTheme
}: {
  children: ReactNode;
  initialTheme?: ThemeName | null;
}) {
  const [theme, setThemeState] = useState<ThemeName>(() => initialTheme ?? readStoredTheme());

  useEffect(() => {
    if (initialTheme) {
      setThemeState(initialTheme);
    }
  }, [initialTheme]);

  useEffect(() => {
    document.documentElement.dataset.theme = theme;
    window.localStorage.setItem(STORAGE_KEY, theme);
    const color = theme === "light" ? "#f4f2ec" : "#0f0f0f";
    document.querySelector("meta[name='theme-color']")?.setAttribute("content", color);
  }, [theme]);

  const value = useMemo(() => ({
    theme,
    setTheme: setThemeState
  }), [theme]);

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

export function useTheme(): ThemeContextValue {
  const context = useContext(ThemeContext);
  if (!context) {
    throw new Error("useTheme must be used within ThemeProvider");
  }
  return context;
}
