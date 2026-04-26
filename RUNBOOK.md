# Runbook — SupportEngineerChallenge

## Service overview
- **Service:** SupportEngineerChallenge.Api
- **Purpose:** Minimal task tracker (create + list tasks)
- **Data store:** SQLite (`app.db` in the API working directory)

## Common commands

**Run locally**
```bash
cd src/SupportEngineerChallenge.Api
dotnet run
```

**Run tests**
```bash
dotnet test
```

## Key endpoints
- `GET /api/tasks?userId={id}&limit={n}`
- `POST /api/tasks`

## Using log artifacts

- **Create-task 500:** Inspect `artifacts/sample_api_log.txt` (or production logs). Look for the `CreateTask request` line — `X-Client-Timestamp present=False` or `length=0` indicates missing/invalid header. The stack trace shows `FormatException` at `DateTime.Parse`.
- **Slow list:** Look for `ListTasks completed` lines with high `elapsedMs` (e.g. `artifacts/sample_slow_list_log.txt`). Correlate `userId` and `limit` with slow requests and confirm the endpoint filters in SQL rather than after loading data in memory

## Troubleshooting checklist

### “Create task fails with 500”
- Check API logs in console.
- Verify request payload and headers.
- Look for `X-Client-Timestamp present=False` or invalid timestamp values e.g "".
- Confirm the API returns `201 Created` when the timestamp header is missing or invalid; the server should fall back to `DateTime.UtcNow`.
- Confirm invalid `userId` or `title` returns `400 Bad Request`, not an unhandled exception.

### “Tasks list is slow”
- Confirm dataset size (seed can be large).
- Confirm the list endpoint applies `Where`, `OrderByDescending`, and `Take` before `ToListAsync`.
- Confirm there is an index on `(UserId, CreatedAt)` in the EF model.
- Compare `ListTasks completed` elapsed time before and after the query fix.

### “Duplicates / wrong order after refresh”
- Compare API response vs UI rendering.
- Refresh repeatedly in the UI and confirm the row count remains constant.
- Confirm `refresh()` replaces `state.tasks` with the latest response instead of concatenating.
- Confirm the UI displays newest-first order.
- Remember to clear cache in UI to refresh javascript. (Ctrl+Shift+R OR cmd+Shift+R)

## Verification steps 
- Run `dotnet test` from the repo root. (Consider adding Microsoft.NET.Test.Sdk package)
- Create tasks from the UI and via Swagger.
- Create a task without `X-Client-Timestamp`; expect `201 Created`.
- Create a task with an empty title or missing user; expect `400 Bad Request`.
- Refresh tasks repeatedly; confirm no duplicate rows and newest-first ordering.
- Validate `GET /api/tasks?userId=user-001&limit=50` returns only `user-001` tasks.
- Validate list logs show lower latency after database-side filtering and limiting.

## Rollback / mitigation 
- Roll back to last known good version.
- If create 500s recur, temporarily have clients always send valid ISO timestamps while the backend is investigated.
- If list latency regresses, temporarily reduce the maximum allowed `limit` and disable large seed data in non-production environments.
- If UI duplication recurs, force a hard refresh or clear UI state on user changes as a short-term mitigation.
