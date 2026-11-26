# Club API contract

| Method | Endpoint | Description |
| --- | --- | --- |
| GET | `/api/clubs` | Retrieve all clubs |
| GET | `/api/clubs/{id}` | Retrieve a specific club |
| POST | `/api/clubs` | Create a club |
| PUT | `/api/clubs/{id}` | Update a club |
| DELETE | `/api/clubs/{id}` | Delete a club |

Club responses contain `clubId`, `name`, and `location`. Create and update requests require `name` and `location`, each up to 100 characters.

The controller handles HTTP requests and passes work to the service. The service applies business rules and maps between DTOs and entities. It calls `IClubRepository`, which the application resolves to `ClubRepository`. The repository uses EF Core to read and write club records in SQLite.
