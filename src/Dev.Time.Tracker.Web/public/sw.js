const SHELL = "dtt-shell-v1";
const RUNTIME = "dtt-runtime";

const PRECACHE = [
  "/",
  "/index.html",
  "/manifest.webmanifest",
  "/icons/icon-192.png",
  "/icons/icon-512.png",
  "/icons/icon-512-maskable.png",
  "/icons/apple-touch-icon.png"
];

self.addEventListener("install", (event) => {
  event.waitUntil(
    caches.open(SHELL)
      .then((cache) => Promise.all(
        PRECACHE.map((url) => cache.add(url).catch(() => undefined))
      ))
      .then(() => self.skipWaiting())
  );
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(
        keys
          .filter((key) => key.startsWith("dtt-shell-") && key !== SHELL)
          .map((key) => caches.delete(key))
      ))
      .then(() => self.clients.claim())
  );
});

self.addEventListener("fetch", (event) => {
  const request = event.request;
  if (request.method !== "GET" && request.method !== "POST") {
    return;
  }

  const url = new URL(request.url);
  if (shouldBypass(url, request)) {
    return;
  }

  if (request.method === "POST") {
    if (url.pathname === "/api/calculate-hours") {
      event.respondWith(networkThenCache(request));
    }
    return;
  }

  event.respondWith(networkThenCache(request));
});

function shouldBypass(url, request) {
  if (url.pathname === "/api/health") {
    return true;
  }

  if (url.origin !== self.location.origin && !isFontRequest(url)) {
    return request.mode === "navigate";
  }

  return url.pathname.startsWith("/@")
    || url.pathname.startsWith("/@fs")
    || url.pathname.includes("/@vite")
    || url.pathname.includes("/@react-refresh");
}

function isFontRequest(url) {
  return url.hostname === "fonts.googleapis.com"
    || url.hostname === "fonts.gstatic.com";
}

async function networkThenCache(request) {
  const cacheKey = request.clone();
  try {
    const response = await fetch(request);
    if (shouldStore(response, request)) {
      const cache = await caches.open(RUNTIME);
      await cache.put(cacheKey, response.clone());
    }
    return response;
  } catch (error) {
    const cached = await caches.match(cacheKey) || await caches.match(request);
    if (cached) {
      return cached;
    }

    if (request.mode === "navigate") {
      const shell = await caches.match("/index.html") || await caches.match("/");
      if (shell) {
        return shell;
      }
    }

    throw error;
  }
}

function shouldStore(response, request) {
  if (!response || !response.ok) {
    return false;
  }
  if (request.method !== "GET" && request.method !== "POST") {
    return false;
  }
  return response.type === "basic" || response.type === "cors";
}
