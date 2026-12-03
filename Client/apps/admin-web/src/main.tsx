import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import { App } from "./app/App";
import { FloatingLanguageSwitcher } from "./shared/i18n/LanguageSwitcher";
import { Toaster } from "./shared/ui/Toaster";
import "./shared/ui/public-design.css";
import "./app/portal-shell.css";
import "./styles.css";
import "./pages/LandingPage.css";
import "./shared/ui/account-access.css";
import "./shared/ui/record-directory.css";

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <BrowserRouter>
      <App />
      {/* Language dropdown; on desktop the portal shows it in the top bar instead. */}
      <FloatingLanguageSwitcher />
      {/* Operation messages of every page (top right). */}
      <Toaster />
    </BrowserRouter>
  </StrictMode>,
);
