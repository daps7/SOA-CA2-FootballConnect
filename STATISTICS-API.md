# Football statistics API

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

## Club statistics and league table

Authenticated administrators, managers and players can compare club performance and standings.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/api/statistics/clubs` | Retrieve statistics for all clubs |
| GET | `/api/statistics/clubs/{id}` | Retrieve statistics for one club |
| GET | `/api/statistics/league-table` | Retrieve ranked league standings |

Standings are calculated from completed fixtures and their goal records on each request. Clubs are ranked by points, goal difference, and goals scored, all descending, then by club name and ID ascending.

| ID | Acceptance criterion |
| --- | --- |
| CS01 | Users can retrieve statistics for all clubs. |
| CS02 | Users can retrieve individual club statistics. |
| CS03 | Only completed matches contribute to statistics. |
| CS04 | Home and away matches are included. |
| CS05 | Wins, draws and losses are calculated correctly. |
| CS06 | Goals scored and conceded are calculated correctly. |
| CS07 | Goal difference is calculated correctly. |
| CS08 | Wins award three points, draws one and losses zero. |
| CS09 | League standings are ordered by points. |
| CS10 | Goal difference and goals scored act as tie-breakers. |
| CS11 | Clubs without completed matches display zero statistics. |
| CS12 | Nonexistent clubs return 404. |
| CS13 | Unauthenticated requests return 401. |
| CS14 | Standings automatically update when results change. |
