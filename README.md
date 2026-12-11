# ChatRoom

An ASP.NET Core chat application: registration, login, chat rooms, room
membership and messages. This is my solution of the
[ChatRoom Legacy Code Exam](docs/05.Working-with-Legacy-Code-Exam.docx).

- **Name:** Hristofor Georgiev
- **Class:** TODO

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server Express LocalDB (installed with Visual Studio), or any other SQL
  Server instance. Only the web application needs it, the tests do not.

## Database setup

The default connection string in `ChatRoom.WebApp/appsettings.json` uses
LocalDB, so on Windows there is nothing to configure. The database is created
and seeded the first time the application starts.

To use another SQL Server, set the connection string outside the repository:

```text
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection string>" --project ChatRoom.WebApp
```

Since Entity Framework Core 7 connections are encrypted by default. A local
server without a trusted certificate also needs `TrustServerCertificate=True`.

## Run and test

From the solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

The application listens on <https://localhost:13369> and
<http://localhost:13370>.

Demonstration accounts (the password is the same as the username): `guest`,
`guest2` and `maria`.

## Projects

| Project | Contents |
| --- | --- |
| `ChatRoom.Data` | Entities, `ApplicationDbContext` and seed data |
| `ChatRoom.Services` | Service interfaces, implementations and their models |
| `ChatRoom.WebApp` | Controllers, form models, views and Identity pages |
| `ChatRoom.Tests.Common` | In-memory test database |
| `ChatRoom.Tests` | Service and controller tests |

## Changes

### Upgrade to .NET 10

All five projects target `net10.0`.

| Package | Before | After |
| --- | --- | --- |
| Entity Framework Core, SqlServer, Tools | 6.0.11 | 10.0.16 |
| Entity Framework Core InMemory | 7.0.0 | 10.0.16 |
| ASP.NET Core Identity (EntityFrameworkCore, UI) and Diagnostics | 6.0.11 | 10.0.16 |
| Microsoft.NET.Test.Sdk | 17.1.0 | 18.13.0 |
| NUnit | 3.13.3 | 4.6.1 |
| NUnit3TestAdapter | 4.2.1 | 6.4.0 |
| NUnit.Analyzers | 3.3.0 | 4.15.0 |
| Moq | 4.18.3 | 4.20.72 |
| coverlet.collector | 3.1.2 | 10.1.1 |

Removed packages:

- `Microsoft.AspNetCore.Identity` 2.2.0: obsolete, its types come with
  `Microsoft.AspNetCore.Identity.EntityFrameworkCore`.
- `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation`: obsolete in .NET 10 and
  never enabled in `Program.cs`.
- `Microsoft.VisualStudio.Web.CodeGeneration.Design`: a scaffolding tool, not
  used by the application.

The Login and Register pages load their validation scripts from the
application's own `wwwroot/lib`, because Identity UI 10 no longer provides them
at the old path.

### Refactoring

- The controllers depend only on `IChatService`, `IHomeService`,
  `IMessageService` and `IUserService`. They keep the request handling,
  validation and HTTP responses; the queries are in the services.
- All database calls are asynchronous. `EnsureCreated` ran synchronously in
  the `ApplicationDbContext` constructor, so on every request. It now runs once,
  asynchronously, when the application starts.
- A new room and its owner's membership are saved together, so a failure can no
  longer leave a room without members.
- `TestDb` no longer blocks on asynchronous calls with `Wait()`.

### Room membership

- The room owner can add users who are not members and remove members. After a
  change the room page shows the current member list.
- The rules are in `UserService`, which returns a `MembershipResult`. It checks
  the room, the owner and the selected user on every request, regardless of what
  the page displays.
- The owner is listed on the Remove page but cannot be removed, because that
  would leave the room without anyone able to open and manage it.
- Only members can post in a room. Otherwise a removed user could keep sending
  messages from a page that is still open.

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. Existing third-party license files
are retained in `ChatRoom.WebApp/wwwroot/lib`.
