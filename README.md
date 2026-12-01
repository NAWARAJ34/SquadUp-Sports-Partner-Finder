# SquadUp – Campus Sports Partner Finder

An ASP.NET Core MVC web app (.NET 10) with a SQL Server LocalDB database. Players can create a profile, host games and join games, and organisers can record attendance.

The project is split into three components:

| Component | Owner | Covers |
|---|---|---|
| Admin | Shamim Ahmed | Players, sign-in, change and reset password |
| Management | Swornima Thapa | Hosting, editing, publishing, cancelling and completing games |
| Registration | Nawaraj Baruwal | Joining, leaving and rejoining games, My games, attendance |

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server Express LocalDB (included with Visual Studio, or install "SQL Server Express LocalDB")
- VS Code with the **C# Dev Kit** extension (optional)

## Run the website

```
git clone https://github.com/NAWARAJ34/SquadUp-Sports-Partner-Finder.git
cd SquadUp-Sports-Partner-Finder
dotnet run --project SQUADUP-MVC/SquadUp.Web
```

Then open **http://localhost:5080**.

On the first run the app creates the `SquadUpTeam` database and all tables and stored procedures automatically. No demo accounts are created, so register a new account to start.

If port 5080 is busy:

```
dotnet run --project SQUADUP-MVC/SquadUp.Web --urls http://localhost:5090
```

## Run the tests

```
dotnet test SquadUp.Tests.Admin          # 71 tests
dotnet test SquadUp.Tests.Management     # 70 tests
dotnet test SquadUp.Tests.Registration   # 59 tests
dotnet test SQUADUP-Final.sln            # all 200 tests
```

## Database

- Server: `(localdb)\MSSQLLocalDB`
- Database: `SquadUpTeam`
- Authentication: Windows Authentication
- The connection string is in `SQUADUP-MVC/SquadUp.Web/appsettings.json`.

## Project structure

```
SQUADUP-MVC/SquadUp.Web
├── Controllers      presentation layer (MVC controllers)
├── Models           middle layer (clsPlayer, clsGame, clsRegistration and collections)
├── Data             data access (clsDataConnection, DatabaseSetup)
├── Database         SQL scripts: tables (1x) and stored procedures (2x)
├── Views            Razor pages
└── wwwroot          CSS and images
SquadUp.Tests.Admin / .Management / .Registration   MSTest unit tests
```
