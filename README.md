# DanielProject (DDD) – Layers (Domain, Application, Infrastructure, API)

Architecture created following a separation of concepts:
- **Domain**: Entities, enums and Domain Rules
- **Application**: DTOs, Contracts and Orchestration
- **Infrastructure**: EF Core (DbContext, Migrations), Repositories, Token e File Storage
- **API**: Endpoints, DI, middleware, Authentication/JWT, rate limiting
- **Frontend**: React (Vite)

## How to run (Docker Compose)
**In the main folder**
```bash
docker compose up --build
```

- **API**: http://localhost:5001 (Swagger: `/swagger`)
- **Frontend**: http://localhost:5174
- **SQL Server**: localhost:1434

### Variables
- `SA_PASSWORD` (default: `D@nProject1`)
- `JWT_KEY` (default: `SuperSecretDevelopmentKey_ChangeMe`) - **I kept it to not change in other places**

> The Api apliy **EF Core Migrations** automatically in the program (`Database.Migrate()`), and also run an initial seed.

## Structure

```
src/
  DanielProject.Domain/
  DanielProject.Application/
  DanielProject.Infrastructure/
  DanielProject.Api/
frontend/
docker-compose.yml
```

## DDD/Layering

- **Domain**: Entities.
- **Application**: Interfaces (ex.: `IDocumentRepository`, `IFileStorage`, `ITokenService`, `IUsersProvider`), DTOs (ex.: `DocumentService`, `AuthService`).
- **Infrastructure**: Interfaces and **Migrations**.
- **API**: Controllers call **Application** services and resolve the `CurrentUser` from *claims* o JWT.

## Credentials to test (Mock)
- Admin: `admin@company.com` / `Admin@123`
- Manager: `manager@company.com` / `Manager@123`
- Contributor: `contributor@company.com` / `Contributor@123`
- Viewer: `viewer@company.com` / `Viewer@123`

## Migrations (dev)
To crdeeate a new mirgation (out of Docker), from this folder `src/DanielProject.Infrastructure`:
```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add NewChange -s ../DanielProject.Api -c AppDbContext
dotnet ef database update -s ../DanielProject.Api -c AppDbContext
```
