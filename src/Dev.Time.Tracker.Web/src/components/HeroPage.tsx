import { useEffect, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import {
  addInventory,
  changeJob,
  createIntegration,
  createServer,
  devLogin,
  getCatalog,
  getMe,
  getWorld,
  joinServer,
  listIntegrations,
  logout,
  ingestEvent,
  revokeIntegration,
  type Catalog,
  type HeroSheet,
  type Integration,
  type WorldOverview
} from "../rpgApi";

export function HeroPage() {
  const [sheet, setSheet] = useState<HeroSheet | null>(null);
  const [catalog, setCatalog] = useState<Catalog | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function reload() {
    const [me, cat] = await Promise.all([getMe(), getCatalog()]);
    setSheet(me);
    setCatalog(cat);
  }

  useEffect(() => {
    void reload().catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha ao carregar."));
  }, []);

  async function onLogin(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setBusy(true);
    setError(null);
    try {
      await devLogin({
        email: String(form.get("email") ?? ""),
        displayName: String(form.get("displayName") ?? ""),
        handle: String(form.get("handle") ?? "") || undefined,
        jobSlug: String(form.get("jobSlug") ?? "") || undefined,
        archetypeSlug: String(form.get("archetypeSlug") ?? "") || undefined
      });
      await reload();
    } catch (ex) {
      setError(ex instanceof Error ? ex.message : "Login falhou.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="app">
      <header className="masthead">
        <div>
          <p className="kicker">Ficha</p>
          <h1>Herói</h1>
          <p className="lede">Existe sozinho. Um servidor (empresa) é opcional.</p>
        </div>
      </header>

      {error && <p className="error">{error}</p>}

      {!sheet && catalog && (
        <form className="ledger" onSubmit={onLogin}>
          <section>
            <h2>Entrar (dev)</h2>
            <div className="grid">
              <label>Nome<input name="displayName" required placeholder="Ada" /></label>
              <label>Email<input name="email" type="email" required placeholder="ada@example.com" /></label>
              <label>Handle<input name="handle" placeholder="ada" /></label>
              <label>Classe (cargo)
                <select name="jobSlug" defaultValue="dev">
                  {catalog.jobs.map((job) => <option key={job.slug} value={job.slug}>{job.name}</option>)}
                </select>
              </label>
              <label>Arquétipo
                <select name="archetypeSlug" defaultValue="barbaro">
                  {catalog.archetypes.map((a) => <option key={a.slug} value={a.slug}>{a.name}</option>)}
                </select>
              </label>
            </div>
            <button type="submit" disabled={busy}>{busy ? "Entrando…" : "Criar / entrar"}</button>
          </section>
        </form>
      )}

      {sheet && (
        <div className="ledger">
          <section>
            <h2>{sheet.hero.displayName}</h2>
            <p className="lede">{sheet.job.name} · {sheet.archetype.name} · {sheet.ranking.title}</p>
            <p>XP total {sheet.totalXp.toLocaleString("pt-BR")} · progresso {sheet.ranking.progressInRanking.toFixed(0)}%</p>
            <dl className="attr-grid">
              <div><dt>Carisma</dt><dd>{sheet.hero.attributes.charisma}</dd></div>
              <div><dt>Força</dt><dd>{sheet.hero.attributes.strength}</dd></div>
              <div><dt>Agilidade</dt><dd>{sheet.hero.attributes.agility}</dd></div>
              <div><dt>Inteligência</dt><dd>{sheet.hero.attributes.intelligence}</dd></div>
              <div><dt>Stamina</dt><dd>{sheet.hero.attributes.stamina}</dd></div>
            </dl>
            {catalog && (
              <label>Evoluir classe
                <select defaultValue={sheet.job.slug} onChange={(e) => void changeJob(e.target.value).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"))}>
                  {catalog.jobs.map((job) => <option key={job.slug} value={job.slug}>{job.name}</option>)}
                </select>
              </label>
            )}
            <button type="button" className="ghost" onClick={() => void logout().then(() => setSheet(null))}>Sair</button>
          </section>

          <section>
            <h2>Servidor</h2>
            {sheet.server ? (
              <p>
                {sheet.server.name} · convite <code>{sheet.server.inviteCode}</code>
                {sheet.guild ? ` · guild ${sheet.guild.name}` : ""}
                {sheet.party ? <> · <Link to="/party">{sheet.party.name}</Link> (raid XP {sheet.party.sharedXp})</> : null}
                {" "}· <Link to="/dashboard">Dashboard da empresa</Link>
              </p>
            ) : (
              <WorldJoin onDone={reload} onError={setError} />
            )}
          </section>

          {sheet.server && (
            <IntegrationsSection sheet={sheet} onError={setError} />
          )}

          <section>
            <h2>Inventário</h2>
            <ul>
              {sheet.inventory.map((item) => <li key={item.id}>{item.name} ({item.kind})</li>)}
            </ul>
            <InventoryForm onDone={reload} onError={setError} />
          </section>

          <section>
            <h2>Sidequest / evento</h2>
            <QuestForm heroExternalId={sheet.hero.email || sheet.hero.handle || sheet.hero.id} catalog={catalog} onDone={reload} onError={setError} />
          </section>

          <section>
            <h2>XP recente</h2>
            <ul>
              {sheet.recentXp.map((row, i) => (
                <li key={`${row.recordedAt}-${i}`}>{row.source}: {row.amount} {row.note}</li>
              ))}
            </ul>
          </section>
        </div>
      )}
    </div>
  );
}

function WorldJoin({ onDone, onError }: { onDone: () => Promise<void>; onError: (msg: string) => void }) {
  return (
    <div className="grid">
      <form onSubmit={(e) => {
        e.preventDefault();
        const name = String(new FormData(e.currentTarget).get("name") ?? "");
        void createServer(name).then(onDone).catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha"));
      }}>
        <label>Nova empresa (servidor)<input name="name" required placeholder="Acme" /></label>
        <button type="submit">Criar servidor</button>
      </form>
      <form onSubmit={(e) => {
        e.preventDefault();
        const code = String(new FormData(e.currentTarget).get("inviteCode") ?? "");
        void joinServer(code).then(onDone).catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha"));
      }}>
        <label>Código de convite<input name="inviteCode" required /></label>
        <button type="submit">Entrar</button>
      </form>
    </div>
  );
}

function InventoryForm({ onDone, onError }: { onDone: () => Promise<void>; onError: (msg: string) => void }) {
  return (
    <form onSubmit={(e) => {
      e.preventDefault();
      const data = new FormData(e.currentTarget);
      void addInventory(String(data.get("name")), String(data.get("kind") ?? "certification"))
        .then(onDone)
        .catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha"));
      e.currentTarget.reset();
    }}>
      <div className="grid">
        <label>Item<input name="name" required placeholder="AWS SAA" /></label>
        <label>Tipo
          <select name="kind">
            <option value="certification">certificação</option>
            <option value="course">curso</option>
            <option value="formation">formação</option>
          </select>
        </label>
      </div>
      <button type="submit">Adicionar</button>
    </form>
  );
}

function QuestForm({
  heroExternalId,
  catalog,
  onDone,
  onError
}: {
  heroExternalId: string;
  catalog: Catalog | null;
  onDone: () => Promise<void>;
  onError: (msg: string) => void;
}) {
  return (
    <form onSubmit={(e) => {
      e.preventDefault();
      const data = new FormData(e.currentTarget);
      void ingestEvent({
        schema: "devtracker.event.v1",
        source: "manual",
        externalId: String(data.get("externalId")),
        heroExternalId,
        questType: String(data.get("questType")),
        kind: String(data.get("kind")),
        difficulty: Number(data.get("difficulty") || 1),
        status: "completed",
        parentExternalId: String(data.get("parentExternalId") || "") || null,
        occurredAt: new Date().toISOString()
      }).then(onDone).catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha"));
    }}>
      <div className="grid">
        <label>Id externo<input name="externalId" required placeholder="SIDE-1" /></label>
        <label>Tipo
          <select name="questType" defaultValue="sidequest">
            {(catalog?.questTypes ?? []).map((t) => <option key={t.slug} value={t.slug}>{t.name}</option>)}
          </select>
        </label>
        <label>Kind
          <select name="kind" defaultValue="sidequest">
            <option value="mob">mob</option>
            <option value="boss">boss</option>
            <option value="sidequest">sidequest</option>
          </select>
        </label>
        <label>Dificuldade<input name="difficulty" type="number" min={1} defaultValue={1} /></label>
        <label>Pai (boss)<input name="parentExternalId" placeholder="EPIC-1" /></label>
      </div>
      <button type="submit">Completar quest</button>
    </form>
  );
}

function IntegrationsSection({ sheet, onError }: { sheet: HeroSheet; onError: (msg: string) => void }) {
  const serverId = sheet.server?.id;
  const [world, setWorld] = useState<WorldOverview | null>(null);
  const [items, setItems] = useState<Integration[]>([]);
  const [issuedKey, setIssuedKey] = useState<string | null>(null);
  const canManage = sheet.isServerOwner || sheet.isGuildLeader || sheet.isPartyLeader;

  async function reload() {
    if (!serverId) {
      return;
    }
    const [w, list] = await Promise.all([getWorld(), listIntegrations(serverId)]);
    setWorld(w);
    setItems(list);
  }

  useEffect(() => {
    void reload().catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha ao carregar integrações."));
  }, [serverId]);

  if (!serverId) {
    return null;
  }

  return (
    <section>
      <h2>Integrações</h2>
      <p className="lede">Webhook e API key da organização. A chave só aparece na criação.</p>
      {issuedKey && (
        <p>Guarde a API key: <code>{issuedKey}</code></p>
      )}
      <ul>
        {items.map((item) => (
          <li key={item.id}>
            {item.name} ({item.sourceSlug}) · <code>{item.keyPrefix}…</code>
            {item.revokedAt ? " · revogada" : (
              <>
                {" "}· <code>{item.webhookUrl}</code>
                {canManage && (
                  <button type="button" className="ghost" onClick={() => {
                    void revokeIntegration(item.id).then(reload).catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha"));
                  }}>Revogar</button>
                )}
              </>
            )}
          </li>
        ))}
      </ul>
      {canManage && (
        <form onSubmit={(e) => {
          e.preventDefault();
          const data = new FormData(e.currentTarget);
          const scope = String(data.get("scope") ?? "server");
          const guildId = scope === "guild"
            ? (String(data.get("guildId") || "") || world?.membership?.guildId || null)
            : null;
          const partyId = scope === "party"
            ? (String(data.get("partyId") || "") || world?.membership?.partyId || null)
            : null;
          void createIntegration({
            name: String(data.get("name")),
            sourceSlug: String(data.get("sourceSlug")),
            serverId,
            guildId: guildId || null,
            partyId: partyId || null
          }).then((created) => {
            setIssuedKey(created.apiKey ?? null);
            return reload();
          }).catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha"));
        }}>
          <div className="grid">
            <label>Nome<input name="name" required placeholder="Jira Acme" /></label>
            <label>Fonte<input name="sourceSlug" required placeholder="jira" /></label>
            <label>Escopo
              <select name="scope" defaultValue={sheet.isServerOwner ? "server" : sheet.isGuildLeader ? "guild" : "party"}>
                {sheet.isServerOwner && <option value="server">Servidor (empresa)</option>}
                {(sheet.isServerOwner || sheet.isGuildLeader) && <option value="guild">Guild</option>}
                <option value="party">Party</option>
              </select>
            </label>
            {sheet.isServerOwner && (
              <>
                <label>Guild (opcional no escopo guild)
                  <select name="guildId" defaultValue={world?.membership?.guildId ?? ""}>
                    <option value="">Minha guild</option>
                    {(world?.guilds ?? []).map((g) => <option key={g.id} value={g.id}>{g.name}</option>)}
                  </select>
                </label>
                <label>Party (opcional no escopo party)
                  <select name="partyId" defaultValue={world?.membership?.partyId ?? ""}>
                    <option value="">Minha party</option>
                    {(world?.parties ?? []).map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
                  </select>
                </label>
              </>
            )}
          </div>
          <button type="submit">Criar integração</button>
        </form>
      )}
    </section>
  );
}
