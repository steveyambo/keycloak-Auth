# GameStore API with Keycloak authentication

Minimal ASP.NET Core API for managing a game catalogue. SQLite stores the data and Keycloak issues the JWT bearer tokens required to change the catalogue.

## Prerequisites

- .NET SDK 10
- Docker Desktop (for Keycloak)

## Start locally

1. Create the local Keycloak environment file and replace the placeholder password:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Start Keycloak:

   ```powershell
   docker compose up -d
   ```

3. Start the API:

   ```powershell
   dotnet run
   ```

The API is available at `http://localhost:5153`. On its first start it applies the SQLite migrations and creates the local `GameStore.db` database.

To stop Keycloak without deleting its persistent volume:

```powershell
docker compose down
```

## Configure Keycloak

Open the Keycloak administration console at `http://localhost:8080` and sign in with the credentials from `.env`.

Create the following resources:

1. Realm: `gamestore`
2. Client: `gamestore-api`
   - Client type: OpenID Connect
   - Client authentication: disabled (public client, for local testing)
   - Direct access grants: enabled
3. In the client scopes, add an **Audience** protocol mapper that includes `gamestore-api` in the access-token audience.
4. Create a test user and set a non-temporary password.

The API validates tokens from `http://localhost:8080/realms/gamestore` and expects the audience `gamestore-api`. These values are configured in `Program.cs`.

## Authentication test

With a Keycloak test user, request a token (replace the placeholders):

```powershell
$token = (Invoke-RestMethod `
  -Method Post `
  -Uri "http://localhost:8080/realms/gamestore/protocol/openid-connect/token" `
  -ContentType "application/x-www-form-urlencoded" `
  -Body "client_id=gamestore-api&grant_type=password&username=<user>&password=<password>"
).access_token
```

Use it when writing to the games catalogue:

```powershell
$headers = @{ Authorization = "Bearer $token" }

Invoke-RestMethod `
  -Method Post `
  -Uri "http://localhost:5153/games" `
  -Headers $headers `
  -ContentType "application/json" `
  -Body '{"name":"The Legend of Zelda","genreId":1,"price":59.99,"releaseDate":"2026-01-01"}'
```

## Endpoints

| Method | Route | Authentication | Description |
| --- | --- | --- | --- |
| `GET` | `/games` | No | List games |
| `GET` | `/games/{id}` | No | Get one game |
| `POST` | `/games` | Bearer token | Create a game |
| `PUT` | `/games/{id}` | Bearer token | Update a game |
| `DELETE` | `/games/{id}` | Bearer token | Delete a game |
| `GET` | `/genres` | No | List seeded genres |

Game write requests use this shape:

```json
{
  "name": "The Legend of Zelda",
  "genreId": 1,
  "price": 59.99,
  "releaseDate": "2026-01-01"
}
```

`name` is required and limited to 50 characters; `genreId` must be between 1 and 60; `price` must be between 1 and 100.

## Verification

```powershell
dotnet restore
dotnet build --no-restore
docker compose --env-file .env config --quiet
```

## Security notes

- `.env` and the SQLite database are intentionally excluded from Git.
- `RequireHttpsMetadata = false` and the HTTP Keycloak URL are local-development settings. Use HTTPS and configuration values supplied through secure environment variables in production.
- The dependency set pins `SQLitePCLRaw.lib.e_sqlite3` to `3.53.3` to avoid the known vulnerability in version `2.1.11` pulled transitively by older EF Core SQLite packages.
