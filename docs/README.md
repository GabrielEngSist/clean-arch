# Documentação — Dev Tracker

Plataforma híbrida: **calculadora de horas/XP** (calendário real) e **RPG de carreira** para uma empresa de tecnologia (servidor = empresa, guild = área, party = squad).

```mermaid
flowchart LR
  Calc[Calculadora]
  Hero[Ficha]
  Dash[Dashboard]
  Ingest[Webhooks]
  Calc --> Hero
  Hero --> Dash
  Ingest --> Hero
```

## Guias

| Guia | Conteúdo |
|---|---|
| [Começar](getting-started.md) | Rodar API + SPA, banco, login |
| [Calculadora](calculator.md) | Horas, ranking, CLI, links curtos |
| [Herói e mundo](hero-and-world.md) | Ficha, servidor, guild, party, classes |
| [Dashboard](dashboard.md) | Fila, eventos, fórum, RH, certificados |
| [Integrações](integrations.md) | API keys, webhooks, ingestão de quests |
| [API](api.md) | Todas as rotas HTTP |
| [Arquitetura](architecture.md) | Camadas, persistência, OpenAPI |

## Papéis

| Papel | Quem é | Pode |
|---|---|---|
| Herói | Qualquer pessoa logada | Ficha, XP próprio, discutir no fórum, ir a eventos |
| Dono do servidor | Quem criou a empresa | Tudo do servidor, integrações no nível da empresa, marcar RH |
| Líder de guild / party | Flags no membership | Quests da área, aceitar certificados, integração no escopo |
| Moderador (RH) | `IsModerator` (dono atribui) | Tipos de evento, presentes, revisão final de certificados, encerrar eventos |

O herói **existe sem servidor**. Dashboard, fórum e integrações exigem pertencer a uma empresa.
