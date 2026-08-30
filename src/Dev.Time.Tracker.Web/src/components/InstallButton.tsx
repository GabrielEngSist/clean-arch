import { useEffect, useState } from "react";

type InstallPrompt = Event & {
  prompt: () => Promise<void>;
  userChoice: Promise<{ outcome: "accepted" | "dismissed" }>;
};

function isStandalone(): boolean {
  return window.matchMedia("(display-mode: standalone)").matches
    || ("standalone" in navigator && Boolean((navigator as Navigator & { standalone?: boolean }).standalone));
}

export function InstallButton() {
  const [prompt, setPrompt] = useState<InstallPrompt | null>(null);
  const [installed, setInstalled] = useState(() => isStandalone());

  useEffect(() => {
    function onPrompt(event: Event) {
      event.preventDefault();
      setPrompt(event as InstallPrompt);
    }

    function onInstalled() {
      setInstalled(true);
      setPrompt(null);
    }

    window.addEventListener("beforeinstallprompt", onPrompt);
    window.addEventListener("appinstalled", onInstalled);
    return () => {
      window.removeEventListener("beforeinstallprompt", onPrompt);
      window.removeEventListener("appinstalled", onInstalled);
    };
  }, []);

  const ios = /iphone|ipad|ipod/i.test(navigator.userAgent);

  if (installed) {
    return null;
  }

  if (!prompt && ios) {
    return (
      <button
        type="button"
        className="install-app"
        title="No Safari: Compartilhar → Adicionar à Tela de Início"
      >
        Instalar
      </button>
    );
  }

  if (!prompt) {
    return null;
  }

  return (
    <button
      type="button"
      className="install-app"
      onClick={() => {
        void prompt.prompt().then(async () => {
          const choice = await prompt.userChoice;
          if (choice.outcome === "accepted") {
            setPrompt(null);
          }
        });
      }}
    >
      Instalar
    </button>
  );
}
