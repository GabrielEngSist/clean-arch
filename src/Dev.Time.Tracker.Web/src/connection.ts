import { useEffect, useState } from "react";

async function probeServer(): Promise<boolean> {
  if (!navigator.onLine) {
    return false;
  }

  try {
    const response = await fetch("/api/health", {
      cache: "no-store",
      headers: { "X-DTT-Probe": "1" }
    });
    return response.ok;
  } catch {
    return false;
  }
}

export function useConnection(): boolean {
  const [online, setOnline] = useState(() => navigator.onLine);

  useEffect(() => {
    let cancelled = false;

    async function refresh() {
      const next = await probeServer();
      if (!cancelled) {
        setOnline(next);
      }
    }

    function goOffline() {
      setOnline(false);
    }

    function goOnline() {
      void refresh();
    }

    function onVisibility() {
      if (document.visibilityState === "visible") {
        void refresh();
      }
    }

    window.addEventListener("online", goOnline);
    window.addEventListener("offline", goOffline);
    document.addEventListener("visibilitychange", onVisibility);
    void refresh();
    const timer = window.setInterval(refresh, 20000);

    return () => {
      cancelled = true;
      window.clearInterval(timer);
      window.removeEventListener("online", goOnline);
      window.removeEventListener("offline", goOffline);
      document.removeEventListener("visibilitychange", onVisibility);
    };
  }, []);

  return online;
}
