# Follow-up Ticket 

**Title:** Add observability and regression coverage for task API reliability  
**Priority:** P2  
**Owner:** Support Engineering / API team 

## Description
The immediate task API and UI bugs have been fixed, but the service needs better operational guardrails so similar issues are detected before customers report them. Add endpoint-level monitoring, structured error tracking, and regression coverage for create/list workflows.

## Acceptance criteria
- [ ] Dashboard includes request volume, error rate, and latency for `POST /api/tasks` and `GET /api/tasks`.
- [ ] Alert fires when `GET /api/tasks` p95 latency exceeds the agreed threshold for 10 minutes.
- [ ] Alert fires when `POST /api/tasks` 5xx rate exceeds the agreed threshold for 5 minutes.
- [ ] Structured logs include request path, status code, elapsed time, `userId`, and whether optional client timestamp parsing succeeded.
- [ ] Regression tests cover missing/invalid timestamp headers, list limit ordering, and UI refresh behavior.
- [ ] A migration strategy exists for database indexes instead of depending only on `EnsureCreated`.

## Notes / context
- Create endpoint: `src/SupportEngineerChallenge.Api/Endpoints/TaskEndpoints.cs`
- List endpoint and query performance: `src/SupportEngineerChallenge.Api/Endpoints/TaskEndpoints.cs`
- SQLite model/index configuration: `src/SupportEngineerChallenge.Api/Data/AppDbContext.cs`
- UI refresh behavior: `src/SupportEngineerChallenge.Api/wwwroot/main.js`
- Diagnostic artifacts: `artifacts/sample_api_log.txt`, `artifacts/sample_slow_list_log.txt`
