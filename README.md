# Project Management System

A web application for tracking tasks and projects inside an organization. It started as an internship project and
grew as a university project, including a web application security analysis. It is under development and not
deployed in production.

## Features

- Tasks with subtasks, routine (recurring) tasks, custom statuses and a calendar view
- Custom tables with nested sub-tables, cell colours and Excel / CSV import and export
- Daily work log, notes with file attachments, tags and task reports
- Four roles, temporary role assignment and task-level permissions
- Activity log, notifications, recycle bin and user anonymization
- English and Turkish user interface

## Tech stack

| Part | Technologies |
|---|---|
| Backend | ASP.NET Core (.NET 9), Entity Framework Core, SQLite, JWT, BCrypt |
| Frontend | React 19, TypeScript, Vite, Tailwind CSS 4, react-i18next |
| Tests | xUnit (258 tests), Vitest (171 tests) |

## Security

The application was analysed in an isolated local lab: findings were reproduced, fixed and re-tested, and the API
was scanned with OWASP ZAP (administrator account only). This is a course analysis, not an independent audit.
Details (in Turkish): [findings](docs/guvenlik/BULGULAR.md), [measurements](docs/guvenlik/OLCUMLER.md),
[security mechanisms](docs/guvenlik/MEKANIZMALAR.md).

## Running locally

Requirements: .NET 9 SDK, Node.js, and the EF Core CLI (`dotnet tool install --global dotnet-ef`).

**Backend** (http://localhost:5132)

```sh
cd Backend
dotnet user-secrets set "Jwt:Key" "<random string, at least 32 characters>"
dotnet user-secrets set "Bootstrap:AdminEmail" "<admin email>"
dotnet user-secrets set "Bootstrap:AdminPassword" "<password, at least 10 characters>"
dotnet ef database update
dotnet run
```

There is no public registration. The first administrator is created from the `Bootstrap` settings when the database
is empty, and administrators create the other accounts.

**Frontend** (http://localhost:5173)

```sh
cd Frontend
npm install
npm run dev
```

## Tests

```sh
cd Backend.Tests && dotnet test    # stop a running backend first
cd Frontend && npm test
```
