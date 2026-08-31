# Integrações e ingestão

Cada integração pertence a um **servidor**, com escopo opcional de **guild** ou **party** (não os dois). A chave em texto (`dtrk_…`) aparece **só na criação**.

Não use mais webhook por `source` global. URL: `/webhooks/{integrationId}`.

## Quem cria / revoga

| Escopo | Quem |
|---|---|
| Servidor (empresa inteira) | Dono |
| Guild | Líder daquela guild ou dono |
| Party | Líder da party, líder da guild pai ou dono |

Membros listam (prefixo da key, URL do webhook). Sem reexibir o secret.

## Como usar na UI

Na [ficha](hero-and-world.md), seção **Integrações**:

1. Nome + fonte (`jira`, `github`, `custom`, … — único por servidor)
2. Escopo: servidor / guild / party
3. Copie a API key e a URL `…/webhooks/{id}`
4. **Revogar** invalida a key (401)

## Autenticação

Dois modos, mesma key:

1. `Authorization: Bearer dtrk_…` em `POST /api/events` ou no webhook
2. HMAC SHA-256 do body: `X-Webhook-Signature` ou `X-Hub-Signature-256` (`sha256=` + hex). Secret = a API key

Integração revogada ou hash errado → **401**. Herói fora do membership/escopo → **403**, sem quest/XP.

## Sessão vs key

- Cookie na SPA: `POST /api/events` só para o `heroExternalId` **do herói da sessão**
- Integração: qualquer herói **membro do escopo**; `heroExternalId` é email, handle, subject ou id

Payload canônico `devtracker.event.v1` (ver [`requests/IngestEvent.http`](../requests/IngestEvent.http)):

```json
{
  "schema": "devtracker.event.v1",
  "source": "jira",
  "externalId": "PROJ-123",
  "heroExternalId": "ada@example.com",
  "questType": "story",
  "kind": "mob",
  "difficulty": 2,
  "status": "completed",
  "occurredAt": "2026-08-31T00:00:00Z"
}
```

`kind`: `mob`, `boss`, `sidequest`. Completar de novo o mesmo `source`+`externalId` é idempotente.

## CRUD HTTP (sessão)

| Método | Rota | Corpo / query |
|---|---|---|
| `GET` | `/api/integrations?serverId=` | lista |
| `POST` | `/api/integrations` | `{ name, sourceSlug, serverId, guildId?, partyId? }` → `apiKey` uma vez |
| `DELETE` | `/api/integrations/{id}` | revoga |

Resposta de criação inclui `webhookUrl`.
