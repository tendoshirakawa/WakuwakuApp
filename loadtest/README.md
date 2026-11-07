# Load test

The test plan and results are in `{Gdrive}\開発\WakuwakuApp\06_Testing\test-plan.md`.

## Before you start

- You need the .NET SDK with `dotnet-ef`, k6, and `sqlcmd`.
- Run every command from the repository root (the folder that has `WakuwakuApp.slnx`).
- Close memory-heavy apps first. A 10-minute run of the average scenario was stopped once because the PC ran low on memory, so the recorded run used `-e DURATION=9m`.

## Steps

Use a separate database, so that the test clicks do not mix with the demo data.

```powershell
# 1. Create the database for the load test.
dotnet ef database update --project WakuwakuApp.Api --connection "Server=(localdb)\MSSQLLocalDB;Database=WakuwakuApp_Load;Trusted_Connection=True"

# 2. Start the app in Release and Production mode, using that database.
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ASPNETCORE_URLS = "http://localhost:5152"
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=WakuwakuApp_Load;Trusted_Connection=True"
dotnet run --project WakuwakuApp.Api -c Release --no-launch-profile

# 3. In another window, run a scenario: average (9 clicks a second for 10 minutes) or peak (300 a second for 3 minutes).
k6 run -e SCENARIO=average loadtest/clicks.js

# 4. Stop the app and close that window, because it keeps the environment variables above. Then delete the database.
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "ALTER DATABASE WakuwakuApp_Load SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE WakuwakuApp_Load"
```

Options for a shorter run or for finding the limit:

```powershell
k6 run -e SCENARIO=peak -e DURATION=1m -e RATE=1000 loadtest/clicks.js
```

k6 sends a different `X-Forwarded-For` for each virtual user, so that the rate limit counts each one as a separate phone. This only works when k6 sends to the app on the same PC.
