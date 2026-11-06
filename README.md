# WakuwakuApp

A click-measuring app rebuilt with ASP.NET Core, EF Core and SQL Server LocalDB.
People press a button when they feel excited, and each click is saved to the database.

## Requirements

- .NET 10 SDK
- SQL Server LocalDB
- EF Core tools: `dotnet tool install --global dotnet-ef`

## Run the app

Run these commands in the `WakuwakuApp.Api` folder.

```
dotnet ef database update
dotnet run --launch-profile https
```

Then open https://localhost:7121.

## Run the tests

Run this command in the repository root. The integration tests need SQL Server LocalDB.

```
dotnet test
```
