# Волонтёрский портал ВУЗа

Модульный монолит: **.NET 8** (Domain → Application → Infrastructure → Api), **PostgreSQL**, **EF Core**, **ASP.NET Core Identity + JWT + refresh**, **MinIO**, **React 18 + Vite + TypeScript + Mantine v7**.

## Быстрый старт (Docker)

```bash
docker compose up --build
```

- API: `http://localhost:5256` (Swagger: `/swagger`)
- Веб (nginx + статика, прокси `/api` на backend): `http://localhost:8080`
- PostgreSQL: `localhost:5432` (postgres / postgres, БД `volunteerportal`)
- MinIO: `http://localhost:9000` (консоль `9001`, пользователь `minioadmin` / `minioadmin`)

Первичный администратор (сид из `SeedAdmin` в конфиге Docker): `admin@university.local` / `Admin123!`.

## Локальная разработка без Docker (только API)

1. Поднимите PostgreSQL и MinIO (или используйте `docker compose up postgres minio minio-init`).
2. Строка подключения в `src/VolunteerPortal.Api/appsettings.Development.json`.
3. Миграции уже в репозитории; при изменении модели:

   ```bash
   dotnet ef migrations add Name --project src/VolunteerPortal.Infrastructure --startup-project src/VolunteerPortal.Api --context AppDbContext --output-dir Data/Migrations
   ```

4. Запуск API:

   ```bash
   dotnet run --project src/VolunteerPortal.Api
   ```

5. Фронтенд (`web/`): установите Node.js 20+, затем:

   ```bash
   cd web
   npm install
   npm run dev
   ```

   Vite проксирует `/api` на `http://localhost:5256` (см. `web/vite.config.ts`).

## Тесты

Юнит-тесты (без Docker / Testcontainers):

```bash
dotnet test VolunteerPortal.sln --filter "Category!=Integration"
```

Интеграционные тесты API (нужен запущенный Docker):

```bash
dotnet test VolunteerPortal.sln --filter "Category=Integration"
```

Фронтенд (Vitest + Testing Library):

```bash
cd web && npm install && npm test
```

## Документация требований

См. [instruction.md](instruction.md) (роли, REST `/api/v1`, UI-маршруты, тема Mantine).
