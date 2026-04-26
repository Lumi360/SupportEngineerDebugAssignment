# Incident Summary

**Title:**  Task creation failures, slow task lists, and duplicate UI rows  
**Date:**  2026-04-26
**Severity:**  SEV-2

## Impact
- Users intermittently saw `500 Internal Server Error` when creating tasks.
- Users with larger task histories experienced slow task list loads.
- UI users saw duplicate rows and confusing ordering after refreshing the task list.

## Detection
- Customer reports described intermittent add failures, slow task lists, and duplicate/out-of-order rows.
- `artifacts/sample_api_log.txt` showed task creation failures with `X-Client-Timestamp present=False length=0` followed by a `FormatException`.
- `artifacts/sample_slow_list_log.txt` showed elevated list latency, including a 1847ms request.

## Timeline (UTC)
- 21:30 — Reviewed customer reports and provided log artifacts.
- 21:45 — Confirmed create-task 500 root cause from `DateTime.Parse` on an empty timestamp header.
- 22:00 — Identified list endpoint loading all task rows before filtering by user.
- 22:30 — Identified UI refresh concatenating task results and sorting oldest-first.
- 23:50 — Implemented backend and frontend fixes with focused tests.

## Root cause
- `POST /api/tasks` parsed `X-Client-Timestamp` before validating whether the header was present or valid. Empty timestamps threw `FormatException` and surfaced as 500s.
- `GET /api/tasks` executed `ToListAsync()` before filtering, ordering, and limiting, causing the API to load every task row into memory for each list request.
- The UI appended refreshed task results to existing state and sorted ascending by `createdAt`, creating duplicate rows and unexpected ordering.
- The UI also randomly (`Math.Random`) sent an empty timestamp header, making the backend timestamp bug appear intermittent.

## Mitigation / resolution
- The backend now validates required fields first and safely falls back to `DateTime.UtcNow` when the timestamp header is missing or invalid.
- The list endpoint now filters by `userId`, orders by `CreatedAt`, and applies `limit` in the EF/SQLite query before materializing rows.
- The EF model now defines an index on `(UserId, CreatedAt)`.
- The UI now replaces task state on refresh, keeps newest-first ordering, and always sends a valid ISO client timestamp.

## Verification
- Added API tests for missing timestamp handling and list limit/newest-first behavior.
- Existing tests verify successful create and user-specific list filtering.
- Manual verification should include repeated task creation and repeated refreshes in the browser.

## Follow-ups / action items
- [ ] Add production alerting for elevated 5xx responses on `POST /api/tasks`.
- [ ] Add latency alerts for `GET /api/tasks` by percentile.
- [ ] Consider database migrations for schema/index changes instead of relying on `EnsureCreated`.
- [ ] Add lightweight UI regression coverage for refresh state replacement.
