# Referência da API

Base: `http://localhost:5230`. SPA usa o mesmo origin via proxy `/api`. Cookie `dtt.sid` nas rotas autenticadas. OpenAPI: `/openapi/v1.json`.

Erros comuns: `401` sessão/key inválida, `403` fora do escopo, `400` `{ "error": "…" }`.

## Saúde, cálculo, ranking, shares

| Método | Rota | Auth |
|---|---|---|
| `GET` | `/api/health` | não |
| `POST` | `/api/calculate-hours` | não |
| `POST` | `/api/ranking` | não |
| `GET` | `/api/ranking/curves?n=` | não |
| `POST` | `/api/shares` | não |
| `GET` | `/api/shares/{id}` | não |

Detalhe: [calculadora](calculator.md). Exemplos em [`requests/`](../requests/).

## Auth

| Método | Rota | Notas |
|---|---|---|
| `POST` | `/api/auth/dev-login` | `{ email, displayName, handle?, jobSlug?, archetypeSlug? }` — se `Auth:AllowDevLogin` |
| `POST` | `/api/auth/oidc` | exige `Auth:Authority` + usuário JWT |
| `POST` | `/api/auth/logout` | limpa cookie |
| `GET` | `/api/auth/me` | ficha resumida |

## RPG

Sessão obrigatória, salvo o catálogo.

| Método | Rota |
|---|---|
| `GET` | `/api/catalog` |
| `GET` | `/api/heroes/me` |
| `POST` | `/api/heroes/me/job` `{ jobSlug }` |
| `POST` | `/api/heroes/me/inventory` `{ name, kind?, earnedOn?, issuer? }` |
| `POST` | `/api/heroes/me/hours-xp` `{ start, end, hours, xpPerHour? }` |
| `POST` | `/api/servers` `{ name }` |
| `POST` | `/api/servers/join` `{ inviteCode, guildId?, partyId? }` |
| `GET` | `/api/world` |
| `POST` | `/api/guilds` `{ serverId, name, parentGuildId? }` |
| `POST` | `/api/parties` `{ guildId, name }` |
| `GET` | `/api/parties/{partyId}` |
| `POST` | `/api/memberships` `{ targetHeroId, serverId, guildId?, partyId?, isPartyLeader, isGuildLeader, isModerator? }` |
| `POST` | `/api/quest-types` | slug, name, kind, baseXp, atributos |

## Integrações e ingestão

| Método | Rota | Auth |
|---|---|---|
| `GET` | `/api/integrations?serverId=` | sessão + membro |
| `POST` | `/api/integrations` | sessão + dono/líder |
| `DELETE` | `/api/integrations/{id}` | sessão + dono/líder |
| `POST` | `/api/events` | cookie (self) **ou** `Authorization: Bearer` |
| `POST` | `/webhooks/{integrationId}` | Bearer e/ou HMAC |

Ver [integrações](integrations.md).

## Comunidade / dashboard

Sessão + membership.

| Método | Rota |
|---|---|
| `GET` | `/api/dashboard` |
| `POST` | `/api/gathering-types` `{ slug, name, kind, attendanceXp, organizerXp }` — `kind`: `Mandatory` \| `Optional` |
| `POST` | `/api/gatherings` `{ typeId, title, description?, startsAt, challenges?, extraXp? }` |
| `POST` | `/api/gatherings/{id}/join` |
| `POST` | `/api/gatherings/{id}/rate` `{ rating }` |
| `POST` | `/api/gatherings/{id}/settle` |
| `POST` | `/api/gathering-challenges/{id}/answers` `{ body }` |
| `POST` | `/api/forum/threads` `{ kind, title, body, relatedQuestId? }` — `kind`: `Quest` \| `Faq` \| `Challenge` |
| `GET` | `/api/forum/threads/{id}` |
| `POST` | `/api/forum/threads/{id}/posts` `{ body }` |
| `POST` | `/api/forum/threads/{id}/solve` |
| `POST` | `/api/social` `{ toHeroId, kind, message }` |
| `POST` | `/api/certificates/{id}/review` `{ approve }` |
