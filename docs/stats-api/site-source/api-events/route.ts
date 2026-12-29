// POST /api/events : le jeu y envoie « partie_terminee » et « piece_terminee ».
// Protégé par la clé STATS_API_KEY (en-tête x-api-key). Cette clé est dans le build du jeu, donc lisible :
// elle écarte le spam banal, pas un attaquant décidé. D'où les contrôles de forme, le doublon refusé
// (session + type + pièce) et la limite de débit par adresse.
import { ipHash } from "@/lib/auth";
import { keyOk, parseEvent, recordEvent } from "@/lib/stats";

const CORS = {
  "Access-Control-Allow-Origin": "*", // le jeu tourne sur un autre domaine (bêta WebGL) ; la clé fait foi
  "Access-Control-Allow-Methods": "POST, OPTIONS",
  "Access-Control-Allow-Headers": "content-type, x-api-key",
  "Access-Control-Max-Age": "86400",
};
const json = (body: unknown, status = 200) => Response.json(body, { status, headers: { ...CORS, "Cache-Control": "no-store" } });

// 60 envois par minute et par adresse (mémoire de l'instance : suffisant contre un script naïf)
const hits = new Map<string, { at: number; n: number }>();
function limited(ip: string) {
  const now = Date.now(), h = hits.get(ip);
  if (!h || now - h.at > 60_000) { hits.set(ip, { at: now, n: 1 }); if (hits.size > 5000) hits.clear(); return false; }
  return ++h.n > 60;
}

export function OPTIONS() {
  return new Response(null, { status: 204, headers: CORS });
}

export async function POST(req: Request) {
  if (!process.env.STATS_API_KEY) return json({ error: "API non configurée." }, 503);
  if (!keyOk(req.headers.get("x-api-key"))) return json({ error: "Clé invalide." }, 401);
  if (limited(ipHash(req.headers))) return json({ error: "Trop d'envois, réessaie dans une minute." }, 429);

  const raw = await req.text();
  if (raw.length > 2048) return json({ error: "Corps trop gros." }, 413);
  let body: unknown;
  try { body = JSON.parse(raw); } catch { return json({ error: "JSON invalide." }, 400); }

  const parsed = parseEvent(body);
  if ("error" in parsed) return json({ error: parsed.error }, 422);
  const created = await recordEvent(parsed.ok);
  return json({ ok: true, duplicate: !created }, created ? 201 : 200);
}
