# Herói e mundo

Metáfora de org de tech:

| RPG | Empresa |
|---|---|
| Servidor | Empresa |
| Guild | Área / diretoria |
| Party | Squad |
| Classe (job) | Cargo |
| Arquétipo | Estilo de trabalho (bárbaro, mago, paladino, …) |
| Quest | Story, bug, PR, incidente, documentação, … |

O herói **pode existir sozinho**. Servidor é opcional até você querer dashboard, party e integrações.

## Ficha (`/hero`)

1. **Criar / entrar** com email e nome
2. Veja XP total, ranking, atributos (carisma, força, agilidade, inteligência, stamina)
3. Troque a **classe** (cargo na escada)
4. **Inventário**: certificação, curso, formação — entram na fila líder → RH (ver [dashboard](dashboard.md))
5. **Sidequest / evento**: completa uma quest manual (`source: manual`) só para o **próprio** herói
6. **Servidor**: criar empresa ou entrar com código de convite
7. **Integrações** (com servidor): ver [integrações](integrations.md)

Aplicar XP de horas: calculadora ou `POST /api/heroes/me/hours-xp` (período + horas). Idempotente por período.

## Mundo (`/party`)

Com servidor ativo:

1. Dono (ou líder de guild) cria **guilds** (áreas)
2. Líderes / dono criam **parties** (squads)
3. Dono ou líder de guild **posiciona** heróis (`POST /api/memberships`): guild, party, flags de líder e, só o dono, **moderador (RH)**
4. A party mostra XP compartilhado de raid (boss + adds). Ranking individual da squad fica **desligado** por padrão

## Catálogo (seed)

**Classes:** Dev → Especialista → Arquiteto → Tech lead → Squad lead → Gestor → Gerente → Superintendente; QA e analista de negócio têm escadas paralelas.

**Arquétipos:** bárbaro, paladino, mago, druida, monge, assassino (peso de XP de quest).

**Tipos de quest:** story, bug, epic, review, incidente, sidequest, pull-request, documentação.

`GET /api/catalog` lista jobs, arquétipos e tipos. Donos autenticados podem cadastrar tipo extra: `POST /api/quest-types`.

## Mentoria

Ao completar quest, líderes da guild/party do herói ganham XP de **mentoria** (valor fixo, teto diário) — não uma fração do XP do report.

## Rotas úteis

| Método | Rota |
|---|---|
| `GET` | `/api/heroes/me` |
| `POST` | `/api/heroes/me/job` `{ jobSlug }` |
| `POST` | `/api/heroes/me/inventory` |
| `POST` | `/api/heroes/me/hours-xp` |
| `POST` | `/api/servers` `{ name }` |
| `POST` | `/api/servers/join` `{ inviteCode, guildId?, partyId? }` |
| `GET` | `/api/world` |
| `POST` | `/api/guilds` / `/api/parties` |
| `GET` | `/api/parties/{partyId}` |
| `POST` | `/api/memberships` |
