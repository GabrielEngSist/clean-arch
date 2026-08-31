# Começar

Requer **.NET SDK 10** (`global.json`: 10.0.400) e **Node** (SPA pinada em `src/Dev.Time.Tracker.Web/.nvmrc`).

## Subir o produto

```bash
dotnet test Dev.Time.Tracker.slnx
dotnet run --project src/Dev.Time.Tracker.Api
cd src/Dev.Time.Tracker.Web && npm install && npm run dev
```

No VS Code / Cursor, use o compound **API + Web**. Na rede local (celular), **API + Web (LAN :80)** ou `src/Dev.Time.Tracker.Web/serve-lan.sh`.

| Superfície | Endereço |
|---|---|
| SPA | http://localhost:5173 |
| API | http://localhost:5230 |
| OpenAPI | http://localhost:5230/openapi/v1.json |
| Health | `GET http://localhost:5230/api/health` |

A SPA faz proxy de `/api` para `127.0.0.1:5230`. Cookie de sessão: `dtt.sid` (HttpOnly, 14 dias).

## Banco

- Com `DATABASE_URL` (ou `ConnectionStrings:Tracker`) no ambiente / `.env` na raiz: **PostgreSQL (Neon)**. `EnsureCreated` + SQL de tabelas novas no start.
- Sem connection string **e** `Database:Provider=InMemory`: store em memória (some ao reiniciar).
- `DATABASE_URL_UNPOOLED` é usado no schema se existir.

Não commite `.env` com senha.

## Login (dev)

1. Abra http://localhost:5173/hero
2. Preencha nome + email (opcional: handle, classe, arquétipo)
3. **Criar / entrar** chama `POST /api/auth/dev-login`

`Auth:AllowDevLogin` (padrão `true`) precisa estar ligado. OIDC (`POST /api/auth/oidc`) só funciona se `Auth:Authority` estiver configurada no host.

Sair: botão na ficha ou `POST /api/auth/logout`.

## Primeiro fluxo sugerido

1. Calculadora em `/` (opcional) — horas e ranking
2. Ficha em `/hero` — criar herói e, se quiser, **criar servidor**
3. Convide colegas com o código de convite
4. `/party` — guilds e squads
5. `/dashboard` — fila, eventos, fórum
6. Na ficha, **Integrações** — API key para Jira/GitHub (dono ou líder)

Exemplos HTTP: pasta [`requests/`](../requests/).
