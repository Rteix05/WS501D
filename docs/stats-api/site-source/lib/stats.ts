// Server only. Statistiques de jeu : enregistrement des événements envoyés par le jeu (POST /api/events)
// et calcul des totaux affichés sur le site (GET /api/stats).
import { createHash, timingSafeEqual } from "node:crypto";
import { getPrisma } from "./prisma";

export const EVENT_TYPES = ["partie_terminee", "piece_terminee", "boss_termine"] as const;
export const BOSSES = ["Ginger", "Aspiro"] as const;
export const GAME_MODES = ["Solo", "Coop", "OUT!"] as const;
export const GAME_ROOMS = ["Chambre", "Couloir", "Couloir d'en bas", "Cuisine", "Salon", "Jardin"] as const;
export const OUTCOMES = ["victoire", "defaite", "abandon"] as const;
const TOYS = ["clic", "kwak", "cosmo", "banana"] as const;
// noms utilisés dans le jeu -> identifiants du site
const TOY_ALIASES: Record<string, string> = { duckbot: "kwak", duck: "kwak", banane: "banana", agentbanane: "banana" };

export type GameEventInput = {
  type: (typeof EVENT_TYPES)[number]; session: string; toy: string; mode: string; players: number;
  room: string; outcome: string | null; pseudo: string | null; score: number | null; durationS: number | null;
  attempts: number | null; grapples: number | null; phones: number | null;
};

/** la clé est comparée sans fuite de timing ; sans STATS_API_KEY configurée, l'API reste fermée */
export function keyOk(given: string | null) {
  const key = process.env.STATS_API_KEY;
  if (!key || !given) return false;
  const a = createHash("sha256").update(given).digest(), b = createHash("sha256").update(key).digest();
  return timingSafeEqual(a, b);
}

const isStr = (v: unknown): v is string => typeof v === "string";
const intIn = (v: unknown, min: number, max: number) => (typeof v === "number" && Number.isInteger(v) && v >= min && v <= max ? v : null);

/** valide le JSON envoyé par le jeu : renvoie l'événement propre, ou le message d'erreur */
export function parseEvent(body: unknown): { ok: GameEventInput } | { error: string } {
  if (!body || typeof body !== "object") return { error: "JSON attendu." };
  const b = body as Record<string, unknown>;
  const type = b.type;
  if (!isStr(type) || !(EVENT_TYPES as readonly string[]).includes(type)) return { error: "type invalide (partie_terminee | piece_terminee | boss_termine)." };
  const session = isStr(b.session) ? b.session.trim() : "";
  if (!/^[A-Za-z0-9_-]{8,64}$/.test(session)) return { error: "session invalide (8 à 64 caractères : lettres, chiffres, - et _)." };
  const toyRaw = isStr(b.toy) ? b.toy.trim().toLowerCase() : "";
  const toy = TOY_ALIASES[toyRaw] ?? toyRaw;
  if (!(TOYS as readonly string[]).includes(toy)) return { error: "toy invalide (clic | kwak | cosmo | banana)." };
  if (!isStr(b.mode) || !(GAME_MODES as readonly string[]).includes(b.mode)) return { error: "mode invalide (Solo | Coop | OUT!)." };
  const players = intIn(b.players, 1, 4);
  if (players === null) return { error: "players doit être un entier de 1 à 4." };
  const durationS = b.durationS == null ? null : intIn(b.durationS, 0, 86_400);
  if (b.durationS != null && durationS === null) return { error: "durationS doit être un entier de 0 à 86400." };

  let room = "", outcome: string | null = null, pseudo: string | null = null, score: number | null = null;
  let attempts: number | null = null, grapples: number | null = null, phones: number | null = null;
  if (isStr(b.outcome)) {
    if (!(OUTCOMES as readonly string[]).includes(b.outcome)) return { error: "outcome invalide (victoire | defaite | abandon)." };
    outcome = b.outcome;
  }
  if (type === "piece_terminee") {
    if (!isStr(b.room) || !(GAME_ROOMS as readonly string[]).includes(b.room)) return { error: "room invalide pour piece_terminee." };
    room = b.room;
  } else if (type === "boss_termine") {
    if (!isStr(b.room) || !(BOSSES as readonly string[]).includes(b.room)) return { error: "room invalide pour boss_termine (Ginger | Aspiro)." };
    room = b.room;
    if (!outcome) return { error: "outcome obligatoire pour boss_termine." };
    attempts = intIn(b.attempts, 1, 99);
    if (attempts === null) return { error: "attempts obligatoire pour boss_termine (entier de 1 à 99)." };
  } else {
    if (!outcome) return { error: "outcome obligatoire pour partie_terminee." };
    if (b.grapples != null) { grapples = intIn(b.grapples, 0, 100_000); if (grapples === null) return { error: "grapples invalide (entier de 0 à 100000)." }; }
    if (b.phones != null) { phones = intIn(b.phones, 0, 8); if (phones === null) return { error: "phones invalide (entier de 0 à 8)." }; }
    if (b.score != null) { score = intIn(b.score, 0, 100_000_000); if (score === null) return { error: "score invalide." }; }
    if (isStr(b.pseudo)) {
      pseudo = b.pseudo.replace(/\s+/g, " ").trim().slice(0, 24) || null;
      if (pseudo && /https?:\/\/|www\./i.test(pseudo)) return { error: "pseudo invalide." };
    }
  }
  return { ok: { type: type as GameEventInput["type"], session, toy, mode: b.mode, players, room, outcome, pseudo, score, durationS, attempts, grapples, phones } };
}

/** enregistre l'événement ; renvoie false si le même (session, type, pièce) existait déjà */
export async function recordEvent(e: GameEventInput) {
  try {
    await getPrisma().gameEvent.create({ data: e });
    return true;
  } catch (err) {
    if ((err as { code?: string }).code === "P2002") return false; // doublon : le jeu a renvoyé le même événement
    throw err;
  }
}

/* ------------------------------------------------------------------ calcul des stats */
export type Stats = {
  generatedAt: string;
  games: { total: number; last7Days: number; perDay: { day: string; n: number }[] };
  players: { avg: number; dist: { players: number; n: number }[] };
  modes: { mode: string; n: number }[];
  toys: { toy: string; n: number }[];
  avgDurationS: number | null;
  outcomes: { victoire: number; defaite: number; abandon: number };
  winRate: number | null; // part de victoires, 0 à 1
  topScores: { pseudo: string; score: number; toy: string; mode: string }[];
  rooms: { room: string; completed: number; avgDurationS: number | null; abandonedHere: number }[];
};

const n = (v: unknown) => Number(v ?? 0);

export async function getStats(): Promise<Stats> {
  const p = getPrisma();
  const done = { type: "partie_terminee" } as const;
  const since7 = new Date(Date.now() - 7 * 86_400_000);
  const since14 = new Date(Date.now() - 13 * 86_400_000);

  const [total, last7, byPlayers, byMode, byToy, dur, byOutcome, top, perDayRaw, roomsDone, roomsDur] = await Promise.all([
    p.gameEvent.count({ where: done }),
    p.gameEvent.count({ where: { ...done, createdAt: { gte: since7 } } }),
    p.gameEvent.groupBy({ by: ["players"], where: done, _count: { _all: true }, orderBy: { players: "asc" } }),
    p.gameEvent.groupBy({ by: ["mode"], where: done, _count: { _all: true }, orderBy: { _count: { mode: "desc" } } }),
    p.gameEvent.groupBy({ by: ["toy"], where: done, _count: { _all: true }, orderBy: { _count: { toy: "desc" } } }),
    p.gameEvent.aggregate({ where: { ...done, durationS: { not: null } }, _avg: { durationS: true } }),
    p.gameEvent.groupBy({ by: ["outcome"], where: done, _count: { _all: true } }),
    p.gameEvent.findMany({ where: { ...done, pseudo: { not: null }, score: { not: null } }, orderBy: [{ score: "desc" }, { createdAt: "asc" }], take: 10, select: { pseudo: true, score: true, toy: true, mode: true } }),
    p.$queryRaw<{ day: Date; n: bigint }[]>`SELECT date_trunc('day', created_at) AS day, count(*) AS n FROM game_events WHERE type = 'partie_terminee' AND created_at >= ${since14} GROUP BY 1 ORDER BY 1`,
    p.gameEvent.groupBy({ by: ["room"], where: { type: "piece_terminee", outcome: "victoire" }, _count: { _all: true }, _avg: { durationS: true } }),
    p.gameEvent.groupBy({ by: ["room"], where: { type: "piece_terminee", outcome: { in: ["defaite", "abandon"] } }, _count: { _all: true } }),
  ]);

  const outcomes = { victoire: 0, defaite: 0, abandon: 0 };
  for (const o of byOutcome) if (o.outcome && o.outcome in outcomes) outcomes[o.outcome as keyof typeof outcomes] = o._count._all;
  const totalPlayers = byPlayers.reduce((s, r) => s + r.players * r._count._all, 0);

  // les 14 derniers jours, jours vides compris
  const dayMap = new Map(perDayRaw.map((r) => [r.day.toISOString().slice(0, 10), n(r.n)]));
  const perDay = Array.from({ length: 14 }, (_, i) => {
    const d = new Date(since14.getTime() + i * 86_400_000).toISOString().slice(0, 10);
    return { day: d, n: dayMap.get(d) ?? 0 };
  });

  const lost = new Map(roomsDur.map((r) => [r.room, r._count._all]));
  const doneMap = new Map(roomsDone.map((r) => [r.room, r]));
  const rooms = GAME_ROOMS.map((room) => ({
    room,
    completed: doneMap.get(room)?._count._all ?? 0,
    avgDurationS: doneMap.get(room)?._avg.durationS != null ? Math.round(doneMap.get(room)!._avg.durationS!) : null,
    abandonedHere: lost.get(room) ?? 0,
  }));

  return {
    generatedAt: new Date().toISOString(),
    games: { total, last7Days: last7, perDay },
    players: { avg: total ? Math.round((totalPlayers / total) * 10) / 10 : 0, dist: byPlayers.map((r) => ({ players: r.players, n: r._count._all })) },
    modes: byMode.map((r) => ({ mode: r.mode, n: r._count._all })),
    toys: byToy.map((r) => ({ toy: r.toy, n: r._count._all })),
    avgDurationS: dur._avg.durationS != null ? Math.round(dur._avg.durationS) : null,
    outcomes,
    winRate: total ? outcomes.victoire / total : null,
    topScores: top.map((r) => ({ pseudo: r.pseudo!, score: r.score!, toy: r.toy, mode: r.mode })),
    rooms,
  };
}

/* ------------------------------------------------------------------ back-office : stats filtrables
   Le type `Stats` ci-dessus (utilisé par le site public) ne change pas : tout ce qui suit est réservé à /admin/stats. */
export const STATS_PERIODS = [14, 30, 90] as const;
export type StatsFilter = { toy?: string; mode?: string; days: number };

/** nettoie les searchParams de la page : une valeur inconnue est ignorée, jamais envoyée à la base */
export function cleanStatsFilter(sp: { toy?: string; mode?: string; jours?: string }): StatsFilter {
  const days = Number(sp.jours);
  return {
    toy: (TOYS as readonly string[]).includes(sp.toy ?? "") ? sp.toy : undefined,
    mode: (GAME_MODES as readonly string[]).includes(sp.mode ?? "") ? sp.mode : undefined,
    days: (STATS_PERIODS as readonly number[]).includes(days) ? days : 30,
  };
}
export const STATS_TOYS = TOYS;

export type RecentGame = { id: number; createdAt: string; toy: string; mode: string; players: number; outcome: string | null; durationS: number | null; score: number | null; pseudo: string | null };
export type AdminStats = Omit<Stats, "games"> & {
  games: Stats["games"] & { inPeriod: number };
  days: number;
  worstRoom: { room: string; abandonedHere: number } | null;
  recent: RecentGame[];
};

export async function getAdminStats(f: StatsFilter): Promise<AdminStats> {
  const p = getPrisma();
  const who = { ...(f.toy ? { toy: f.toy } : {}), ...(f.mode ? { mode: f.mode } : {}) };
  const done = { type: "partie_terminee", ...who } as const;
  const since7 = new Date(Date.now() - 7 * 86_400_000);
  const sincePeriod = new Date(Date.now() - (f.days - 1) * 86_400_000);
  const toy = f.toy ?? null, mode = f.mode ?? null;

  const [total, last7, inPeriod, byPlayers, byMode, byToy, dur, byOutcome, top, perDayRaw, roomsDone, roomsLost, recent] = await Promise.all([
    p.gameEvent.count({ where: done }),
    p.gameEvent.count({ where: { ...done, createdAt: { gte: since7 } } }),
    p.gameEvent.count({ where: { ...done, createdAt: { gte: sincePeriod } } }),
    p.gameEvent.groupBy({ by: ["players"], where: done, _count: { _all: true }, orderBy: { players: "asc" } }),
    p.gameEvent.groupBy({ by: ["mode"], where: done, _count: { _all: true }, orderBy: { _count: { mode: "desc" } } }),
    p.gameEvent.groupBy({ by: ["toy"], where: done, _count: { _all: true }, orderBy: { _count: { toy: "desc" } } }),
    p.gameEvent.aggregate({ where: { ...done, durationS: { not: null } }, _avg: { durationS: true } }),
    p.gameEvent.groupBy({ by: ["outcome"], where: done, _count: { _all: true } }),
    p.gameEvent.findMany({ where: { ...done, pseudo: { not: null }, score: { not: null } }, orderBy: [{ score: "desc" }, { createdAt: "asc" }], take: 10, select: { pseudo: true, score: true, toy: true, mode: true } }),
    p.$queryRaw<{ day: Date; n: bigint }[]>`SELECT date_trunc('day', created_at) AS day, count(*) AS n FROM game_events
      WHERE type = 'partie_terminee' AND created_at >= ${sincePeriod} AND (${toy}::text IS NULL OR toy = ${toy}) AND (${mode}::text IS NULL OR mode = ${mode})
      GROUP BY 1 ORDER BY 1`,
    p.gameEvent.groupBy({ by: ["room"], where: { type: "piece_terminee", outcome: "victoire", ...who }, _count: { _all: true }, _avg: { durationS: true } }),
    p.gameEvent.groupBy({ by: ["room"], where: { type: "piece_terminee", outcome: { in: ["defaite", "abandon"] }, ...who }, _count: { _all: true } }),
    p.gameEvent.findMany({ where: done, orderBy: { createdAt: "desc" }, take: 50, select: { id: true, createdAt: true, toy: true, mode: true, players: true, outcome: true, durationS: true, score: true, pseudo: true } }),
  ]);

  const outcomes = { victoire: 0, defaite: 0, abandon: 0 };
  for (const o of byOutcome) if (o.outcome && o.outcome in outcomes) outcomes[o.outcome as keyof typeof outcomes] = o._count._all;
  const totalPlayers = byPlayers.reduce((s, r) => s + r.players * r._count._all, 0);

  const dayMap = new Map(perDayRaw.map((r) => [r.day.toISOString().slice(0, 10), n(r.n)]));
  const perDay = Array.from({ length: f.days }, (_, i) => {
    const d = new Date(sincePeriod.getTime() + i * 86_400_000).toISOString().slice(0, 10);
    return { day: d, n: dayMap.get(d) ?? 0 };
  });

  const lost = new Map(roomsLost.map((r) => [r.room, r._count._all]));
  const doneMap = new Map(roomsDone.map((r) => [r.room, r]));
  const rooms = GAME_ROOMS.map((room) => ({
    room,
    completed: doneMap.get(room)?._count._all ?? 0,
    avgDurationS: doneMap.get(room)?._avg.durationS != null ? Math.round(doneMap.get(room)!._avg.durationS!) : null,
    abandonedHere: lost.get(room) ?? 0,
  }));
  const worst = rooms.reduce((a, r) => (r.abandonedHere > (a?.abandonedHere ?? 0) ? r : a), null as (typeof rooms)[number] | null);

  return {
    generatedAt: new Date().toISOString(),
    days: f.days,
    games: { total, last7Days: last7, inPeriod, perDay },
    players: { avg: total ? Math.round((totalPlayers / total) * 10) / 10 : 0, dist: byPlayers.map((r) => ({ players: r.players, n: r._count._all })) },
    modes: byMode.map((r) => ({ mode: r.mode, n: r._count._all })),
    toys: byToy.map((r) => ({ toy: r.toy, n: r._count._all })),
    avgDurationS: dur._avg.durationS != null ? Math.round(dur._avg.durationS) : null,
    outcomes,
    winRate: total ? outcomes.victoire / total : null,
    topScores: top.map((r) => ({ pseudo: r.pseudo!, score: r.score!, toy: r.toy, mode: r.mode })),
    rooms,
    worstRoom: worst ? { room: worst.room, abandonedHere: worst.abandonedHere } : null,
    recent: recent.map((r) => ({ ...r, createdAt: r.createdAt.toISOString() })),
  };
}

/** tous les événements (parties et pièces), pour l'export CSV : les plus récents d'abord, 50 000 au plus */
export async function allGameEvents() {
  const rows = await getPrisma().gameEvent.findMany({ orderBy: { createdAt: "desc" }, take: 50_000 });
  return rows.map((r) => ({ ...r, createdAt: r.createdAt.toISOString() }));
}

/* ------------------------------------------------------------------ palier 3 : boss et équipement
   Séparé de `Stats` : le type utilisé par le site public et par /admin/stats ne change pas. */
export type Extras = {
  bosses: { boss: string; fights: number; wins: number; avgAttempts: number | null; avgAttemptsToWin: number | null; avgDurationS: number | null }[];
  tools: {
    grapplesAvg: number | null; grappleGames: number; // coups de grappin par partie, sur les parties qui l'ont indiqué
    phonesAvg: number | null; phoneShare: number | null; phoneGames: number; // téléphones par partie, part des parties jouées avec au moins un
  };
};

const r1 = (v: number | null | undefined) => (v != null ? Math.round(v * 10) / 10 : null);

export async function getExtras(f: { toy?: string; mode?: string } = {}): Promise<Extras> {
  const p = getPrisma();
  const who = { ...(f.toy ? { toy: f.toy } : {}), ...(f.mode ? { mode: f.mode } : {}) };
  const [fights, wins, grap, phones, withPhone] = await Promise.all([
    p.gameEvent.groupBy({ by: ["room"], where: { type: "boss_termine", ...who }, _count: { _all: true }, _avg: { attempts: true } }),
    p.gameEvent.groupBy({ by: ["room"], where: { type: "boss_termine", outcome: "victoire", ...who }, _count: { _all: true }, _avg: { attempts: true, durationS: true } }),
    p.gameEvent.aggregate({ where: { type: "partie_terminee", grapples: { not: null }, ...who }, _avg: { grapples: true }, _count: { _all: true } }),
    p.gameEvent.aggregate({ where: { type: "partie_terminee", phones: { not: null }, ...who }, _avg: { phones: true }, _count: { _all: true } }),
    p.gameEvent.count({ where: { type: "partie_terminee", phones: { gt: 0 }, ...who } }),
  ]);
  const fMap = new Map(fights.map((r) => [r.room, r])), wMap = new Map(wins.map((r) => [r.room, r]));
  return {
    bosses: BOSSES.map((boss) => ({
      boss,
      fights: fMap.get(boss)?._count._all ?? 0,
      wins: wMap.get(boss)?._count._all ?? 0,
      avgAttempts: r1(fMap.get(boss)?._avg.attempts),
      avgAttemptsToWin: r1(wMap.get(boss)?._avg.attempts),
      avgDurationS: wMap.get(boss)?._avg.durationS != null ? Math.round(wMap.get(boss)!._avg.durationS!) : null,
    })),
    tools: {
      grapplesAvg: r1(grap._avg.grapples), grappleGames: grap._count._all,
      phonesAvg: r1(phones._avg.phones), phoneShare: phones._count._all ? withPhone / phones._count._all : null, phoneGames: phones._count._all,
    },
  };
}
