# API de stats : copie de référence du code du site

Le site de présentation (`out-site`, Next.js + Prisma + PostgreSQL, hébergé sur Vercel) n'est pas dans ce dépôt. Ces fichiers sont une **copie de référence** du code de l'API de stats, pour que l'équipe puisse le relire et le retrouver. Ils ne sont pas compilés ici.

| Copie ici | Emplacement dans le site |
|---|---|
| `site-source/lib/stats.ts` | `src/lib/stats.ts` : validation, enregistrement, calcul des stats |
| `site-source/api-events/route.ts` | `src/app/api/events/route.ts` : `POST /api/events` (clé, limite de débit, CORS) |
| `site-source/api-stats/route.ts` | `src/app/api/stats/route.ts` : `GET /api/stats` |
| `site-source/components/GameStats.tsx` | `src/components/GameStats.tsx` : bloc « Ils ont couru » de l'accueil |
| `site-source/migrations/` | `prisma/migrations/` : table `game_events` |

- Mode d'emploi de l'API : `docs/STATS-API.md`.
- Ce que Rafael doit brancher dans le jeu : `docs/STATS-API-RAFAEL.md`.
- La clé d'API (`STATS_API_KEY`) n'est écrite nulle part dans le dépôt : elle est dans les variables d'environnement Vercel du site, et Rahman la transmet à Rafael en privé.
