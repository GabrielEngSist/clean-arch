# Dashboard da empresa

Rota da SPA: [`/dashboard`](../src/Dev.Time.Tracker.Web/src/components/DashboardPage.tsx). Exige herói logado **e** membership em um servidor. API: `GET /api/dashboard`.

## Evolução

No topo: nome, cargo, arquétipo, título de ranking, barra de progresso, atributos e atalhos para [ficha](hero-and-world.md) e party.

## Para concluir

Fila montada a partir de:

- Quests **abertas** suas ou da party (PRs, docs, stories ingestadas ou manuais)
- Eventos ainda abertos (obrigatório vs opcional)
- Desafios de fórum abertos
- Certificados na sua fila (líder ou RH)

## Heróis e carisma

Lista da empresa. Envie:

| Tipo | Quem | Efeito |
|---|---|---|
| Dica / feedback | Qualquer membro | +1 carisma nos dois + XP social |
| Parecer / presente | RH (moderador) ou dono | Presente vira item `gift` aprovado + XP |

## Eventos

Tipos seed: **treinamento** e **palestra** (obrigatórios); **workshop** e **atividade** (opcionais). RH cadastra tipos extras.

Como usar:

1. **Novo evento**: tipo, título, data, desafios (um por linha)
2. Colegas clicam **Participar**
3. Dão **nota** 1–5
4. Respondem desafios → XP extra na hora
5. Organizador ou RH **encerram**: todos os inscritos recebem XP **fixa** do tipo; o organizador recebe XP de host **escalada pela média das notas**

## Fórum, FAQ e desafios públicos

- **Quest / demanda** — discussão de trabalho
- **FAQ** — dicas e problemas
- **Desafio público** — tarefa visível; quem comenta ganha XP de discussão (uma vez por tópico); quem **resolve** (último a responder, autor ou RH) ganha mais XP

Clique no título para comentar o tópico selecionado.

## Certificados (líder → RH)

1. Na ficha, o herói adiciona certificação / curso / formação → status `PendingLeader`
2. Líder da guild/party (ou dono) **aceita** → `PendingHr`
3. RH **aceita** → `Approved` (ou recusa)

O dono vê as duas filas. Presentes do RH pulam a revisão.

## Rotas

| Método | Rota |
|---|---|
| `GET` | `/api/dashboard` |
| `POST` | `/api/gathering-types` |
| `POST` | `/api/gatherings` |
| `POST` | `/api/gatherings/{id}/join` · `/rate` · `/settle` |
| `POST` | `/api/gathering-challenges/{id}/answers` |
| `POST` | `/api/forum/threads` |
| `GET` | `/api/forum/threads/{id}` |
| `POST` | `/api/forum/threads/{id}/posts` · `/solve` |
| `POST` | `/api/social` `{ toHeroId, kind, message }` (`Tip`, `Feedback`, `Gift`, `Opinion`) |
| `POST` | `/api/certificates/{id}/review` `{ approve }` |
