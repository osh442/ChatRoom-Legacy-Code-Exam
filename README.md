# ChatRoom Legacy Code Exam

- **Student:** _<your name>_
- **Class:** _<your class>_

Solution to the Software Engineering exam on maintaining legacy code, based on
the supplied SoftUni exam skeleton.

Read the [exam instructions](docs/05.Working-with-Legacy-Code-Exam.docx).

## Solution summary

### Requirements

- **.NET 10 SDK** (10.0.100 or newer). `global.json` pins SDK 10 and allows
  rolling forward to a newer SDK.
- **SQL Server Express LocalDB** (installed with Visual Studio) for the web
  application. Tests do not need SQL Server.

### Local database setup

The connection string is in `ChatRoom.WebApp/appsettings.json`:

```text
Server=(localdb)\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true
```

The database is created and seeded automatically on first start
(`Database.EnsureCreated()`). To use another SQL Server instance, change
`ConnectionStrings:DefaultConnection`. If a `ChatRoom` database created by the
original .NET 6 skeleton already exists, drop it so it is recreated with the new
relationships:

```text
sqllocaldb start MSSQLLocalDB
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE ChatRoom"
```

### Run and test

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Open `https://localhost:13369` and log in as `guest` / `guest`.

### Framework upgrade

- All five projects retargeted from `net6.0` to `net10.0`.
- Entity Framework Core, SQL Server, InMemory, Identity and ASP.NET Core
  packages aligned to **10.0.15** (InMemory was previously 7.0.0 while the rest
  were 6.0.11).
- Removed the obsolete `Microsoft.AspNetCore.Identity` 2.2.0 package (replaced
  by the `Microsoft.AspNetCore.App` framework reference) and the unused
  `Microsoft.VisualStudio.Web.CodeGeneration.Design` scaffolding package, which
  pulled in vulnerable NuGet client libraries.
- Test packages updated: Microsoft.NET.Test.Sdk 18.12.0, NUnit 4.6.1,
  NUnit3TestAdapter 6.3.1, NUnit.Analyzers 4.15.0, coverlet.collector 10.1.1.
  The unused Moq package was removed.

### Refactoring

- **Service layer:** view/form models moved to `ChatRoom.Services/Models`.
  `IChatService`, `IHomeService`, `IMessageService` and `IUserService` are
  implemented and registered in DI. Controllers no longer use
  `ApplicationDbContext`; they only handle validation, authorization and HTTP
  responses.
- **Async:** all database access uses EF Core async APIs (`ToListAsync`,
  `FirstOrDefaultAsync`, `SaveChangesAsync`, ...) and is awaited through
  services and controller actions.
- POST actions validate the anti-forgery token.

### Bug fixes

- `ChatRoomUser` had no relationship to `ChatRoom`, so deleting a room left
  orphan memberships. The relationship is now configured with cascade delete.
- Any logged-in user could post messages to any room, and an invalid room id
  caused a database error. Posting now requires an existing room and membership.
- The details page queried the database inside a LINQ projection. It also had
  unclosed `<p>` tags and threw a JavaScript error when a room had no messages.
  Messages are now ordered.
- The delete form now posts the room id explicitly.
- The test database name is a GUID instead of `DateTime.Now.Ticks`, so it can
  no longer collide.

### Room membership management

- **Add User** lists users who are not members. **Remove User** lists members
  except the owner.
- Only the room owner can add or remove members; this is enforced in
  `UserService` and in the controller. Missing room or user returns 404,
  a non-owner gets 401, and a duplicate add, removing a non-member or removing
  the owner gets 400 without changing data.
- After a successful change the user is redirected to the room details page
  with the updated member list.

### Tests

22 NUnit tests in `ChatRoom.Tests` use `UnitTestsBase` and `TestDb` (EF Core
InMemory). They cover room details, creation, deletion (including memberships
and messages), editing, a user's rooms, message creation, add/remove candidate
lists, successful add and remove, duplicate adds, invalid room or user, and
non-owner attempts.

---

_Original starter instructions follow._

## Get your own working copy

1. Fork [this repository](https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam)
   to your GitHub account.
2. Clone your fork to your computer and open `ChatRoom.sln`.
3. Keep your changes in your own repository and submit its GitHub URL.

## Starting point and environment

- The five projects currently target **.NET 6**. Upgrading all of them to
  **.NET 10 LTS** is part of the exam and has not been done for you.
- Install the .NET 10 SDK and an IDE that supports it, or use the .NET CLI.
- The web application uses SQL Server. Its default connection string targets
  SQL Server Express LocalDB on Windows; configure a local SQL Server instance
  if you use a different environment.
- Tests have an Entity Framework Core InMemory setup in
  `ChatRoom.Tests.Common`. They must not require a running SQL Server instance.
- Service interfaces, service implementations and test bodies are incomplete.
  Some service files refer to model namespaces that are not yet present.
  Completing the model organization, project references and namespaces is
  part of extracting the service layer.
- The initial Entity Framework Core package versions are inconsistent between
  projects. Align compatible versions during the upgrade.
- Make database operations asynchronous where appropriate and complete the
  room-owner functionality for adding and removing members.

After completing the required upgrade and project changes, verify from the
solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Use the development URL printed by the application. The supplied launch
profile uses `https://localhost:13369` and `http://localhost:13370`.

## Application overview

ChatRoom provides registration, login, chat rooms, room membership and messages.
The existing controllers contain database operations and business logic that
must be extracted into services. The exam also requires completing room-owner
actions for adding and removing members.

The supplied seed contains these demonstration accounts, with the username
also used as the password:

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Submission

Submit the URL of your own GitHub repository containing the complete solution,
implemented tests and updated README. Include your name and class, required
SDK version, local database setup, run/test instructions and a short description
of your changes in the README. Ensure the teacher can access the repository.

Do not commit build outputs, IDE caches, database files or personal credentials.
Passing empty test methods does not meet the testing requirement.

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. Existing third-party license files
are retained in `ChatRoom.WebApp/wwwroot/lib`.
