import { useEffect, useState, type FormEvent } from "react";
import { createGuild, createParty, getMe, getParty, getWorld, type PartySheet, type WorldOverview } from "../rpgApi";

export function PartyPage() {
  const [world, setWorld] = useState<WorldOverview | null>(null);
  const [party, setParty] = useState<PartySheet | null>(null);
  const [error, setError] = useState<string | null>(null);

  async function reload() {
    const me = await getMe();
    if (!me) {
      setWorld(null);
      setParty(null);
      return;
    }
    const next = await getWorld();
    setWorld(next);
    const partyId = next.membership?.partyId ?? me.party?.id;
    if (partyId) {
      setParty(await getParty(partyId));
    } else {
      setParty(null);
    }
  }

  useEffect(() => {
    void reload().catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha ao carregar."));
  }, []);

  async function onGuild(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!world?.server) {
      return;
    }
    const name = String(new FormData(event.currentTarget).get("name") ?? "");
    try {
      await createGuild(world.server.id, name);
      await reload();
    } catch (ex) {
      setError(ex instanceof Error ? ex.message : "Falha");
    }
  }

  async function onParty(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    try {
      await createParty(String(data.get("guildId")), String(data.get("name")));
      await reload();
    } catch (ex) {
      setError(ex instanceof Error ? ex.message : "Falha");
    }
  }

  return (
    <div className="app">
      <header className="masthead">
        <div>
          <p className="kicker">Cooperativo</p>
          <h1>Party</h1>
          <p className="lede">Barra compartilhada da squad. Ranking individual desligado por padrão.</p>
        </div>
      </header>

      {error && <p className="error">{error}</p>}

      {!world?.server && (
        <p>Entre na ficha do herói e crie ou entre em um servidor.</p>
      )}

      {world?.server && (
        <div className="ledger">
          <section>
            <h2>{world.server.name}</h2>
            <p>Convite <code>{world.server.inviteCode}</code></p>
            <form onSubmit={onGuild}>
              <label>Nova guild (área)<input name="name" required placeholder="Engenharia" /></label>
              <button type="submit">Criar guild</button>
            </form>
            {(world.guilds?.length ?? 0) > 0 && (
              <form onSubmit={onParty}>
                <label>Guild
                  <select name="guildId">
                    {world.guilds!.map((g) => <option key={g.id} value={g.id}>{g.name}</option>)}
                  </select>
                </label>
                <label>Party (squad)<input name="name" required placeholder="Squad A" /></label>
                <button type="submit">Criar party</button>
              </form>
            )}
          </section>

          {party && (
            <section>
              <h2>{party.party.name}</h2>
              <p>Guild {party.guild.name} · XP de raid compartilhado {party.party.sharedXp.toLocaleString("pt-BR")}</p>
              <ul>
                {party.members.map((m) => (
                  <li key={m.heroId}>
                    {m.displayName} · {m.jobName}
                    {m.isLeader ? " · líder" : ""}
                    {party.server.individualLeaderboardEnabled && m.totalXp != null
                      ? ` · ${m.totalXp} XP`
                      : ""}
                  </li>
                ))}
              </ul>
            </section>
          )}
        </div>
      )}
    </div>
  );
}
