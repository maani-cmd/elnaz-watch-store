# ELNAZ — Women's Watches E-Commerce (Pakistan)

An original ASP.NET Core MVC (.NET 10) e-commerce web application for **Elnaz**, a women's watch brand in Pakistan with prices in **PKR** and **Cash on Delivery (COD)**.

## Technology Stack
- **Backend:** ASP.NET Core MVC on .NET 10, C#, Entity Framework Core (Code-First with Migrations)
- **Database:** Microsoft SQL Server 2022 (Docker) / Azure SQL Database (Production)
- **Auth & Security:** ASP.NET Core Identity (Admin & Customer roles), DB-persisted Data Protection keys, Anti-forgery tokens, ownership checks
- **Frontend:** HTML5, CSS3, JavaScript, Bootstrap 5 (Ivory, Charcoal & Rose-Gold theme)
- **Testing:** xUnit + `WebApplicationFactory` integration tests + SQLite in-memory tests
- **DevOps:** Docker, Docker Compose, GitHub Actions CI/CD, GitHub Container Registry (`ghcr.io`), Azure App Service (Linux container)

## Entity Relationship Diagram

```mermaid
erDiagram
    ApplicationUser ||--o| CustomerProfile : has
    ApplicationUser ||--o{ Address : has
    ApplicationUser ||--o| Cart : owns
    ApplicationUser ||--o{ Order : places
    ApplicationUser ||--o{ Review : writes

    Category ||--o{ Product : contains
    Product ||--o| ProductImage : has
    Product ||--o{ CartItem : in
    Product ||--o{ OrderItem : ordered_in
    Product ||--o{ Review : receives

    Cart ||--o{ CartItem : contains
    Order ||--|{ OrderItem : contains
    Order ||--o| Payment : has
```

## Local Setup with Docker Compose

1. Copy `.env.example` to `.env` and set your local passwords:
   ```powershell
   Copy-Item .env.example .env
   ```
2. Start SQL Server 2022 and the Elnaz web app:
   ```powershell
   docker compose up --build -d
   ```
3. Open the app in your browser:
   - Storefront: `http://localhost:8090`
   - Health check: `http://localhost:8090/health`
   - SQL Server host port: `localhost,14330`

> Note: This project uses unique `elnaz-` container, image, network, and volume names and host ports `8090` / `14330` so it can run alongside other projects without port conflicts.

## Running Tests Locally
If you have .NET 10 SDK installed:
```powershell
dotnet test Elnaz.slnx
```
If your machine has .NET 11 SDK installed without .NET 10 runtime:
```powershell
$env:DOTNET_ROLL_FORWARD="Major"
dotnet test Elnaz.slnx
```

## Environment Variables
| Variable | Purpose |
| --- | --- |
| `ConnectionStrings__Default` | SQL Server connection string |
| `Admin__Email` | Seeded Admin login email |
| `Admin__Password` | Seeded Admin login password |
| `MSSQL_SA_PASSWORD` | SQL Server SA password for Docker Compose |

## GitHub Actions CI/CD (Docker Hub + Optional Azure Deployment)
- **PRs & Pushes to `main`:** Restores, builds, runs xUnit tests, uploads test results, and builds the Docker image.
- **Pushes to `main`:** Logs in to **Docker Hub**, pushes `<DOCKERHUB_USERNAME>/elnaz-web:latest` and `<DOCKERHUB_USERNAME>/elnaz-web:<sha>`, and uploads an idempotent EF Core migration SQL script artifact (`ef-migrations-sql`).
- **Required GitHub Secrets for Docker Hub:**
  - `DOCKERHUB_USERNAME`: Your Docker Hub username
  - `DOCKERHUB_TOKEN`: A Docker Hub Personal Access Token (with Read & Write permissions)
- **Pull & Run Latest Image from Docker Hub:**
  ```powershell
  docker pull <your-dockerhub-username>/elnaz-web:latest
  ```
- **Production Deploy (`deploy` job):** Runs only when GitHub repository variable `DEPLOY_ENABLED` is `'true'` and requires manual approval in the `production` environment. Uses `AZURE_WEBAPP_NAME` and secret `AZURE_WEBAPP_PUBLISH_PROFILE`, then verifies `/health` returns HTTP `200`.
