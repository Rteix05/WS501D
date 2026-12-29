// GET /api/stats : totaux publics du jeu (aucune donnée perso : les pseudos du top 10 sont ceux du classement).
import { getExtras, getStats } from "@/lib/stats";

export const dynamic = "force-dynamic";

export async function GET() {
  const [stats, extras] = await Promise.all([getStats(), getExtras()]);
  return Response.json({ ...stats, ...extras }, {
    headers: {
      "Access-Control-Allow-Origin": "*",
      "Cache-Control": "public, s-maxage=30, stale-while-revalidate=120",
    },
  });
}
