import { useTheme } from "../theme";

export function ThemeToggle() {
  const { theme, setTheme } = useTheme();

  return (
    <div className="theme-toggle" role="group" aria-label="Tema">
      <button type="button" className={theme === "dark" ? "active" : ""} onClick={() => setTheme("dark")}>
        Noite
      </button>
      <button type="button" className={theme === "light" ? "active" : ""} onClick={() => setTheme("light")}>
        Pergaminho
      </button>
    </div>
  );
}
