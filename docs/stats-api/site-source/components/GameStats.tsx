import { connection } from "next/server";
import { getExtras, getStats, type Extras, type Stats } from "@/lib/stats";

const TOY_NAMES: Record<string, string> = { clic: "Clic", kwak: "Kwak", cosmo: "Cosmo", banana: "Banane" };
const fr = (n: number) => n.toLocaleString("fr-FR");
const mmss = (s: number) => `${Math.floor(s / 60)} min ${String(s % 60).padStart(2, "0")}`;

/** Server component : les chiffres du jeu, lus à chaque requête. Caché tant qu'aucune partie n'est enregistrée. */
export default async function GameStats() {
  await connection();
  let s: Stats, x: Extras;
  try { [s, x] = await Promise.all([getStats(), getExtras()]); } catch { return null; } // base indisponible ou migration pas encore appliquée : la page reste intacte
  if (s.games.total === 0) return null;

  const topToy = s.toys[0], topMode = s.modes[0];
  const maxDay = Math.max(1, ...s.games.perDay.map((d) => d.n));
  const maxRoom = Math.max(1, ...s.rooms.map((r) => r.completed));
  return (
    <section id="chiffres" className="gstats">
      <span className="sec-num mono">Les chiffres</span>
      <h2 className="sec-title">Ils ont couru.</h2>
      <ul className="gs-kpis">
        <li><b>{fr(s.games.total)}</b><span className="mono">parties jouées</span></li>
        <li><b>{fr(s.games.last7Days)}</b><span className="mono">sur les 7 derniers jours</span></li>
        <li><b>{s.players.avg.toLocaleString("fr-FR")}</b><span className="mono">joueurs par partie</span></li>
        <li><b>{s.avgDurationS != null ? mmss(s.avgDurationS) : "-"}</b><span className="mono">durée moyenne</span></li>
        <li><b>{s.winRate != null ? Math.round(s.winRate * 100) + " %" : "-"}</b><span className="mono">parties gagnées</span></li>
        {topToy && <li><b>{TOY_NAMES[topToy.toy] ?? topToy.toy}</b><span className="mono">jouet préféré</span></li>}
        {topMode && <li><b>{topMode.mode}</b><span className="mono">mode le plus joué</span></li>}
        {x.tools.grapplesAvg != null && <li><b>{x.tools.grapplesAvg.toLocaleString("fr-FR")}</b><span className="mono">coups de grappin par partie</span></li>}
        {x.tools.phoneShare != null && <li><b>{Math.round(x.tools.phoneShare * 100)} %</b><span className="mono">des parties avec un téléphone</span></li>}
      </ul>

      <div className="gs-cols">
        <div>
          <h3 className="mono">Parties par jour (14 jours)</h3>
          <ol className="gs-days" aria-label="Parties par jour">
            {s.games.perDay.map((d) => (
              <li key={d.day} title={`${d.day} : ${d.n}`}><i style={{ height: `${Math.max(4, (d.n / maxDay) * 100)}%` }} /></li>
            ))}
          </ol>
        </div>
        <div>
          <h3 className="mono">Pièces terminées</h3>
          <ul className="gs-rooms">
            {s.rooms.map((r) => (
              <li key={r.room}>
                <span>{r.room}</span>
                <i><em style={{ width: `${(r.completed / maxRoom) * 100}%` }} /></i>
                <span className="mono">{r.completed}{r.avgDurationS != null ? ` · ${mmss(r.avgDurationS)}` : ""}</span>
              </li>
            ))}
          </ul>
        </div>
        {x.bosses.some((b) => b.fights > 0) && (
          <div>
            <h3 className="mono">Les boss</h3>
            <ul className="gs-rooms">
              {x.bosses.filter((b) => b.fights > 0).map((b) => (
                <li key={b.boss}>
                  <span>{b.boss}</span>
                  <i><em style={{ width: `${(b.wins / b.fights) * 100}%` }} /></i>
                  <span className="mono">{Math.round((b.wins / b.fights) * 100)} % battu{b.avgAttempts != null ? ` · ${b.avgAttempts.toLocaleString("fr-FR")} essais` : ""}</span>
                </li>
              ))}
            </ul>
          </div>
        )}
        <div>
          <h3 className="mono">Classement</h3>
          {s.topScores.length > 0
            ? <ol className="gs-top">
                {s.topScores.map((t, i) => (
                  <li key={i}><span className="mono">{i + 1}</span><b>{t.pseudo}</b><span>{TOY_NAMES[t.toy] ?? t.toy} · {t.mode}</span><span className="mono">{fr(t.score)}</span></li>
                ))}
              </ol>
            : <p className="mono">Pas encore de score.</p>}
        </div>
      </div>
    </section>
  );
}
