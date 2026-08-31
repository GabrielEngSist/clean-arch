import { BrowserRouter, Route, Routes, useLocation } from "react-router-dom";
import { DashboardPage } from "./components/DashboardPage";
import { CalculatorPage } from "./components/CalculatorPage";
import { HeroPage } from "./components/HeroPage";
import { PartyPage } from "./components/PartyPage";
import { AppShell } from "./components/AppShell";
import { themeFromSearch } from "./params";
import { ThemeProvider } from "./theme";

function ThemedRoutes() {
  const location = useLocation();
  return (
    <ThemeProvider initialTheme={themeFromSearch(location.search)}>
      <AppShell>
        <Routes>
          <Route path="/" element={<CalculatorPage />} />
          <Route path="/s/:shareId" element={<CalculatorPage />} />
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/hero" element={<HeroPage />} />
          <Route path="/party" element={<PartyPage />} />
        </Routes>
      </AppShell>
    </ThemeProvider>
  );
}

export function App() {
  return (
    <BrowserRouter>
      <ThemedRoutes />
    </BrowserRouter>
  );
}
