import { useConnection } from "../connection";

export function OfflineBadge() {
  const online = useConnection();
  if (online) {
    return null;
  }

  return (
    <span className="offline-badge" role="status" title="Sem conexão com o servidor">
      <svg viewBox="0 0 24 24" width="18" height="18" aria-hidden>
        <path
          fill="currentColor"
          d="M2.1 4.2 3.5 2.8 21.2 20.5 19.8 21.9l-3.4-3.4A11 11 0 0 1 12 20c-3.4 0-6.5-1.3-8.8-3.5l1.4-1.4A10.2 10.2 0 0 0 12 18c1.5 0 2.9-.3 4.2-.9l-2.1-2.1A6.5 6.5 0 0 1 12 15c-1.8 0-3.4-.7-4.6-1.8l1.4-1.4A4.5 4.5 0 0 0 12 13c.4 0 .8 0 1.1-.1L2.1 4.2ZM12 4c3.4 0 6.5 1.3 8.8 3.5l-1.4 1.4A10.2 10.2 0 0 0 12 6c-1.2 0-2.3.2-3.4.6L6.9 5A12.6 12.6 0 0 1 12 4Zm0 4c2.1 0 4 .7 5.5 2l-1.4 1.4A5.9 5.9 0 0 0 12 10c-.6 0-1.1.1-1.6.2L8.8 8.6C9.8 8.2 10.9 8 12 8Zm0 10.5a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3Z"
        />
      </svg>
      <span>Offline</span>
    </span>
  );
}
