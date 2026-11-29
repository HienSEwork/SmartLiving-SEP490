import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import { App } from "./app/App";
import { FloatingLanguageSwitcher } from "./shared/i18n/LanguageSwitcher";
import "./styles.css";

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <BrowserRouter>
      <App />
      {/* Vietnamese / English flags; move <LanguageSwitcher /> into the top bar and public header when they are redesigned. */}
      <FloatingLanguageSwitcher />
    </BrowserRouter>
  </StrictMode>,
);
