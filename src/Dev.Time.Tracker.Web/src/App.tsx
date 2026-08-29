import { BrowserRouter, Route, Routes, useLocation } from "react-router-dom";
import { CalculatorPage } from "./components/CalculatorPage";
import { themeFromSearch } from "./params";
import { ThemeProvider } from "./theme";

function ThemedRoutes() {
  const location = useLocation();
  return (
    <ThemeProvider initialTheme={themeFromSearch(location.search)}>
      <Routes>
        <Route path="/" element={<CalculatorPage />} />
        <Route path="/s/:shareId" element={<CalculatorPage />} />
      </Routes>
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
