async function readError(response: Response): Promise<string> {
  try {
    const body = await response.json() as { error?: string };
    return body.error || "Não foi possível completar a solicitação.";
  } catch {
    return "Não foi possível completar a solicitação.";
  }
}

async function rpgFetch(path: string, init?: RequestInit): Promise<Response> {
  return fetch(path, {
    credentials: "include",
    ...init,
    headers: {
      "Content-Type": "application/json",
      ...(init?.headers ?? {})
    }
  });
}

export type HeroSheet = {
  hero: {
    id: string;
    displayName: string;
    email?: string | null;
    handle?: string | null;
    attributes: {
      charisma: number;
      strength: number;
      agility: number;
      intelligence: number;
      stamina: number;
    };
  };
  job: { slug: string; name: string };
  archetype: { slug: string; name: string; description: string };
  totalXp: number;
  ranking: { title: string; index: number; progressInRanking: number; progressToImmortal: number };
  recentXp: { amount: number; source: string; note?: string | null; recordedAt: string }[];
  inventory: { id: string; name: string; kind: string; earnedOn?: string | null; issuer?: string | null }[];
  server?: { id: string; name: string; inviteCode: string } | null;
  guild?: { id: string; name: string } | null;
  party?: { id: string; name: string; sharedXp: number } | null;
  isPartyLeader: boolean;
  isGuildLeader: boolean;
  isServerOwner: boolean;
  isModerator: boolean;
};

export type Catalog = {
  jobs: { slug: string; name: string; ladderOrder: number }[];
  archetypes: { slug: string; name: string; description: string }[];
  questTypes: { slug: string; name: string; kind: string; baseXp: number }[];
};

export type WorldOverview = {
  server: { id: string; name: string; inviteCode: string; individualLeaderboardEnabled: boolean; ownerHeroId?: string } | null;
  guilds?: { id: string; name: string; parentGuildId?: string | null }[];
  parties?: { id: string; guildId: string; name: string; sharedXp: number }[];
  membership?: { guildId?: string | null; partyId?: string | null; isPartyLeader: boolean; isGuildLeader: boolean };
};

export type Integration = {
  id: string;
  name: string;
  sourceSlug: string;
  serverId: string;
  guildId?: string | null;
  partyId?: string | null;
  keyPrefix: string;
  createdAt: string;
  revokedAt?: string | null;
  webhookUrl: string;
  apiKey?: string | null;
};

export async function getCatalog(): Promise<Catalog> {
  const response = await rpgFetch("/api/catalog");
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as Catalog;
}

export async function getMe(): Promise<HeroSheet | null> {
  const response = await rpgFetch("/api/heroes/me");
  if (response.status === 401) {
    return null;
  }
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as HeroSheet;
}

export async function devLogin(body: {
  email: string;
  displayName: string;
  handle?: string;
  jobSlug?: string;
  archetypeSlug?: string;
}): Promise<void> {
  const response = await rpgFetch("/api/auth/dev-login", { method: "POST", body: JSON.stringify(body) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function logout(): Promise<void> {
  await rpgFetch("/api/auth/logout", { method: "POST" });
}

export async function createServer(name: string): Promise<{ inviteCode: string }> {
  const response = await rpgFetch("/api/servers", { method: "POST", body: JSON.stringify({ name }) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as { inviteCode: string };
}

export async function joinServer(inviteCode: string): Promise<void> {
  const response = await rpgFetch("/api/servers/join", { method: "POST", body: JSON.stringify({ inviteCode }) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function getWorld(): Promise<WorldOverview> {
  const response = await rpgFetch("/api/world");
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as WorldOverview;
}

export async function createGuild(serverId: string, name: string): Promise<void> {
  const response = await rpgFetch("/api/guilds", { method: "POST", body: JSON.stringify({ serverId, name }) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function createParty(guildId: string, name: string): Promise<void> {
  const response = await rpgFetch("/api/parties", { method: "POST", body: JSON.stringify({ guildId, name }) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export type PartySheet = {
  party: { id: string; name: string; sharedXp: number };
  guild: { id: string; name: string };
  server: { id: string; name: string; individualLeaderboardEnabled: boolean };
  members: { heroId: string; displayName: string; jobName: string; isLeader: boolean; totalXp: number | null }[];
};

export async function getParty(partyId: string): Promise<PartySheet> {
  const response = await rpgFetch(`/api/parties/${encodeURIComponent(partyId)}`);
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as PartySheet;
}

export async function addInventory(name: string, kind: string): Promise<void> {
  const response = await rpgFetch("/api/heroes/me/inventory", {
    method: "POST",
    body: JSON.stringify({ name, kind })
  });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function changeJob(jobSlug: string): Promise<void> {
  const response = await rpgFetch("/api/heroes/me/job", { method: "POST", body: JSON.stringify({ jobSlug }) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function recordHoursXp(body: {
  start: string;
  end: string;
  hours: number;
  xpPerHour?: number;
}): Promise<{ totalXp: number; title: string; duplicate: boolean }> {
  const response = await rpgFetch("/api/heroes/me/hours-xp", { method: "POST", body: JSON.stringify(body) });
  if (response.status === 401) {
    throw new Error("Entre na ficha do herói antes de aplicar XP.");
  }
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as { totalXp: number; title: string; duplicate: boolean };
}

export async function ingestEvent(event: unknown): Promise<unknown> {
  const response = await rpgFetch("/api/events", { method: "POST", body: JSON.stringify(event) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json();
}

export async function listIntegrations(serverId: string): Promise<Integration[]> {
  const response = await rpgFetch(`/api/integrations?serverId=${encodeURIComponent(serverId)}`);
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as Integration[];
}

export async function createIntegration(body: {
  name: string;
  sourceSlug: string;
  serverId: string;
  guildId?: string | null;
  partyId?: string | null;
}): Promise<Integration> {
  const response = await rpgFetch("/api/integrations", { method: "POST", body: JSON.stringify(body) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as Integration;
}

export async function revokeIntegration(id: string): Promise<void> {
  const response = await rpgFetch(`/api/integrations/${encodeURIComponent(id)}`, { method: "DELETE" });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export type Dashboard = {
  serverId: string;
  serverName: string;
  canLead: boolean;
  canModerate: boolean;
  todos: { kind: string; title: string; href?: string | null; detail?: string | null }[];
  openQuests: { id: string; label: string; status: string; source: string; shared: boolean }[];
  roster: { id: string; displayName: string; jobName?: string | null; isModerator: boolean }[];
  gatherings: {
    id: string;
    title: string;
    typeName: string;
    kind: string;
    status: string;
    startsAt: string;
    enrolled: number;
    challenges: { id: string; prompt: string; extraXp: number }[];
  }[];
  gatheringTypes: { id: string; slug: string; name: string; kind: string; attendanceXp: number; organizerXp: number }[];
  threads: { id: string; kind: string; title: string; status: string; posts: number; createdByHeroId: string }[];
  certificates: { id: string; heroId: string; heroName: string; name: string; kind: string; reviewStatus: string }[];
  social: { id: string; from: string; to: string; kind: string; message: string; createdAt: string }[];
};

export async function getDashboard(): Promise<Dashboard> {
  const response = await rpgFetch("/api/dashboard");
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as Dashboard;
}

export async function createGathering(body: {
  typeId: string;
  title: string;
  description?: string;
  startsAt: string;
  challenges?: string[];
  extraXp?: number;
}): Promise<void> {
  const response = await rpgFetch("/api/gatherings", { method: "POST", body: JSON.stringify(body) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function joinGathering(id: string): Promise<void> {
  const response = await rpgFetch(`/api/gatherings/${encodeURIComponent(id)}/join`, { method: "POST", body: "{}" });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function rateGathering(id: string, rating: number): Promise<void> {
  const response = await rpgFetch(`/api/gatherings/${encodeURIComponent(id)}/rate`, {
    method: "POST",
    body: JSON.stringify({ rating })
  });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function settleGathering(id: string): Promise<void> {
  const response = await rpgFetch(`/api/gatherings/${encodeURIComponent(id)}/settle`, { method: "POST", body: "{}" });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function answerChallenge(id: string, body: string): Promise<void> {
  const response = await rpgFetch(`/api/gathering-challenges/${encodeURIComponent(id)}/answers`, {
    method: "POST",
    body: JSON.stringify({ body })
  });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function createForumThread(body: { kind: string; title: string; body: string }): Promise<void> {
  const response = await rpgFetch("/api/forum/threads", { method: "POST", body: JSON.stringify(body) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function replyForum(id: string, body: string): Promise<void> {
  const response = await rpgFetch(`/api/forum/threads/${encodeURIComponent(id)}/posts`, {
    method: "POST",
    body: JSON.stringify({ body })
  });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function solveForum(id: string): Promise<void> {
  const response = await rpgFetch(`/api/forum/threads/${encodeURIComponent(id)}/solve`, { method: "POST", body: "{}" });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function sendSocial(toHeroId: string, kind: string, message: string): Promise<void> {
  const response = await rpgFetch("/api/social", { method: "POST", body: JSON.stringify({ toHeroId, kind, message }) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function reviewCertificate(id: string, approve: boolean): Promise<void> {
  const response = await rpgFetch(`/api/certificates/${encodeURIComponent(id)}/review`, {
    method: "POST",
    body: JSON.stringify({ approve })
  });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}

export async function createGatheringType(body: {
  slug: string;
  name: string;
  kind: string;
  attendanceXp: number;
  organizerXp: number;
}): Promise<void> {
  const response = await rpgFetch("/api/gathering-types", { method: "POST", body: JSON.stringify(body) });
  if (!response.ok) {
    throw new Error(await readError(response));
  }
}
