# Match API contract

## Endpoints

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/api/matches` | Retrieve all matches |
| GET | `/api/matches/{id}` | Retrieve a specific match |
| POST | `/api/matches` | Schedule a match |
| PUT | `/api/matches/{id}` | Update a match |
| DELETE | `/api/matches/{id}` | Delete a match |
| GET | `/api/clubs/{id}/matches` | Retrieve a club's match history as either the home or away club |

## Acceptance criteria

| ID | Acceptance criteria |
| --- | --- |
| AC01 | A match can be created between two existing clubs. |
| AC02 | All matches can be retrieved. |
| AC03 | An individual match can be retrieved by ID. |
| AC04 | Match information can be updated. |
| AC05 | A match can be deleted. |
| AC06 | A club cannot play against itself. |
| AC07 | A match cannot contain a nonexistent club. |
| AC08 | All matches involving a particular club can be retrieved. |
| AC09 | A match can have a valid status assigned to it. |
| AC10 | Invalid match information is rejected. |

New matches start as Scheduled with a score of 0–0. Match responses will derive each club's score from its goals. Updates accept Scheduled, InProgress, Completed, or Cancelled.
## Match lifecycle

| Current status | Allowed status changes |
| --- | --- |
| Scheduled | InProgress, Cancelled |
| InProgress | Completed, Cancelled |
| Completed | Status stays Completed |
| Cancelled | Status stays Cancelled |

Any status can be kept while editing the fixture details. Invalid transitions return `409 Conflict` before changes are saved. Participating clubs can only change while the fixture is scheduled and has no goals. Managers can delete only scheduled fixtures without recorded goals.
