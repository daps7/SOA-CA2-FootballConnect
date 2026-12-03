# Player statistics API

Administrators, managers and players can view individual player statistics and compare goalscoring performances across clubs. Every route requires authentication.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/api/statistics/players` | Retrieve statistics for all players |
| GET | `/api/statistics/players/{id}` | Retrieve an individual player's statistics |
| GET | `/api/statistics/top-scorers?limit=10` | Retrieve a ranked list of players who have scored |

The leaderboard accepts limits from 1 to 100 and defaults to 10. Players with equal goal totals are ordered by name, then ID. Stoppage-time goals count toward the half in which they were scored. Historical totals by club use the club stored on each goal.

| ID | Acceptance criterion |
| --- | --- |
| PS01 | Users can retrieve statistics for all players. |
| PS02 | Users can retrieve statistics for an individual player. |
| PS03 | Total goals are calculated from existing goal records. |
| PS04 | Players with no goals display zero. |
| PS05 | Top goalscorers are ordered by total goals descending. |
| PS06 | Users can specify how many top goalscorers to retrieve. |
| PS07 | Nonexistent players return 404. |
| PS08 | Unauthenticated requests return 401. |
| PS09 | Historical goals are preserved after player transfers. |
| PS10 | Only completed matches contribute to official statistics. |
| PS11 | Invalid leaderboard limits return 400. |
