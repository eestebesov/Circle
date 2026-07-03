# Circle

Family P2P coordination app — schedule, alarms, chat, finances.

## Stack

- **Circle.App** — .NET MAUI (Android, iOS)
- **Circle.Core** — domain models, crypto, local SQLite
- **Circle.P2P** — WebRTC-ready P2P sync + store-and-forward
- **Circle.LinkServer** — ASP.NET Core minimal API (linking only)

## Run

### Link server

```powershell
dotnet run --project src/Circle.LinkServer
```

Listens on http://localhost:5280 (production: https://circle.junctus.net)

### MAUI app

```powershell
dotnet build src/Circle.App -f net9.0-android
```

Android emulator uses `http://10.0.2.2:5280` for link-server (see `AppSettings.LinkServerBaseUrl`).

## Docs

- [Требования.md](docs/Требования.md)
- [ADR 001 P2P delivery](docs/adr/001-p2p-only-delivery.md)

## Tests

```powershell
dotnet test
```
