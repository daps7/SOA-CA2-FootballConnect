# Resource authorisation

Managers are authorised against their current role and club assignment in the database.

| ID | Acceptance criterion |
| --- | --- |
| RB01 | A manager can update their own club. |
| RB02 | A manager cannot update another club. |
| RB03 | A manager can create players for their own club. |
| RB04 | A manager cannot modify another club's players. |
| RB05 | A manager cannot transfer players to another club. |
| RB06 | A manager can manage fixtures involving their club. |
| RB07 | A manager cannot modify unrelated fixtures. |
| RB08 | A manager can record goals in their club's fixtures. |
| RB09 | A manager cannot modify goals in unrelated fixtures. |
| RB10 | Administrators retain unrestricted club-level access. |
| RB11 | Players cannot perform restricted write operations. |
| RB12 | Changing a resource ID in a request cannot bypass permissions. |

Managers can delete scheduled fixtures involving their club. Only administrators can change fixture participants, subject to the existing restriction after goals are recorded. Goal permissions follow the fixture, including goals scored by the opposition.

Import the accompanying Postman collection and copy its **Resource Authorisation** folder into the FootballConnect collection if desired. Set the base URL, tokens and fixture IDs in Postman using disposable test data.
