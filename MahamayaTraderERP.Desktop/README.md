# MahamayaTraderERP.Desktop (MAUI Blazor Hybrid)

Windows desktop head for Mahamaya Trader ERP. Offline-first: it runs entirely
against a local **SQLite** database and synchronizes with the cloud API in the
background via `MahamayaTraderERP.Offline`.

## ⚠️ Build environment

This project targets `net10.0-windows10.0.19041.0` and requires the **.NET MAUI
workload on a Windows host**. It **cannot be built on macOS/Linux**, which is why it
is deliberately **excluded from `MahamayaTradersERP.sln`** (so the cross-platform
solution keeps building and testing on any OS).

On Windows:

```powershell
dotnet workload install maui
dotnet build  MahamayaTraderERP.Desktop\MahamayaTraderERP.Desktop.csproj
dotnet run -f net10.0-windows10.0.19041.0 --project MahamayaTraderERP.Desktop
```

If the MAUI template plumbing drifts with your installed SDK, scaffold a fresh
`dotnet new maui-blazor` project and drop in the app-specific files (`MauiProgram.cs`,
`Components/`, `Services/`) — the offline/sync engine itself lives in the
cross-platform `MahamayaTraderERP.Offline` project and is fully unit-tested.

## How the pieces fit

- **`MahamayaTraderERP.Offline`** (cross-platform, tested): `LocalDbContext` (SQLite)
  implements the same `IApplicationDbContext` as the cloud context, so the existing
  MediatR handlers (`CreateProduct`, `SearchProducts`, …) run **unchanged offline**.
  Every local change is captured into an **outbox** and uploaded by the `SyncEngine`.
- **This project** supplies the Windows shell + platform services:
  - `MauiConnectivityService` → drives sync on connectivity changes.
  - `MauiCurrentUserService` → stamps the signed-in user onto local changes.
  - `FileDeviceIdProvider` (under `FileSystem.AppDataDirectory`) → stable device id.
- `MauiProgram` registers these **before** `AddOfflineStore(...)` so they override the
  library defaults, then runs `EnsureCreated()` and starts the `SyncScheduler`.

## Authentication (login + transparent refresh)

- **Login**: `Login.razor` → `DesktopAuthService.LoginAsync` → `IAuthApiClient` (`/api/auth/login`).
  Tokens are stored in `SecureTokenStore` (MAUI `SecureStorage`, DPAPI-backed on Windows).
- **Session restore**: on first auth-state evaluation, `DesktopAuthService.EnsureInitializedAsync`
  refreshes the stored refresh token so the user stays signed in across restarts.
- **Auto-refresh**: `AuthTokenHandler` (a `DelegatingHandler` on the sync `HttpClient`) attaches
  the bearer token and, on a `401`, refreshes once and replays the request. Concurrent 401s are
  de-duplicated so the single-use refresh token is not spent twice. The auth client itself uses a
  **bare** `HttpClient` (no handler) so refresh never recurses.
- **Route guard**: `Routes.razor` uses `CascadingAuthenticationState` + `AuthorizeRouteView`;
  `DesktopAuthStateProvider` projects the session (incl. roles) into Blazor authorization, so
  `@attribute [Authorize]` (and role checks) work. Unauthenticated users are redirected to `/login`.

## Server API contract (not yet implemented)

The desktop expects two endpoints on the cloud API (`MahamayaTraderERP.API`). These
are the next slice to build:

- `POST /api/sync/push` — body `PushRequest`, returns `PushResponse`
  (accepted entity ids + conflicts).
- `POST /api/sync/pull` — body `PullRequest` (device id + `sinceUtc`), returns
  `PullResponse` (changes newer than the checkpoint + server time).

Both DTOs are defined in `MahamayaTraderERP.Application.Synchronization` (shared by
client and server). These endpoints are now implemented by `SyncController` +
`PushChangesCommandHandler` / `PullChangesQueryHandler`, which emit changes ordered
by dependency (categories & brands before products) and use last-write-wins by
modification time for conflict detection.
```
