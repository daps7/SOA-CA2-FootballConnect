# Goal API contract

As a football manager, I want to record goals scored during a match so that players can view accurate match results and individual goalscoring statistics.

## Planned endpoints

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/api/goals` | Retrieve all goals |
| GET | `/api/goals/{id}` | Retrieve a specific goal |
| POST | `/api/goals` | Record a goal |
| PUT | `/api/goals/{id}` | Modify a goal |
| DELETE | `/api/goals/{id}` | Remove a goal |
| GET | `/api/matches/{matchId}/goals` | Retrieve goals from a match |
| GET | `/api/players/{playerId}/goals` | Retrieve goals scored by a player |

## Acceptance criteria

| ID | Acceptance criteria |
| --- | --- |
| AC01 | A goal can be recorded for an existing match. |
| AC02 | A goal must be associated with an existing player. |
| AC03 | The player must belong to one of the participating clubs when a new goal is recorded. |
| AC04 | A goal must have a valid minute. |
| AC05 | Stoppage time cannot be negative. |
| AC06 | Goals can be retrieved, updated and deleted. |
| AC07 | Recording or deleting a goal changes the calculated match score. |
| AC08 | Goals can be retrieved by match. |
| AC09 | Goals can be retrieved by player. |
| AC10 | New goals can only be recorded during matches marked InProgress. |
| AC11 | Historical goals remain associated with the original scoring club if a player transfers. |
| AC12 | Invalid goal information is rejected. |

The service will derive the scoring club from the player when recording a goal. Each goal stores that club so a later transfer preserves the historical score. Time corrections keep the original scoring club.

Goal minutes range from 1 through 90. The service will allow positive stoppage time at minutes 45 and 90. An update can correct the scorer or time within the original match.
