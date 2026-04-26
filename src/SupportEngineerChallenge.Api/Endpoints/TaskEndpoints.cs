using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using SupportEngineerChallenge.Api.Data;
using SupportEngineerChallenge.Api.Models;

namespace SupportEngineerChallenge.Api.Endpoints;

public static class TaskEndpoints
{
    public static void MapTaskEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tasks");

        group.MapGet("", async (string userId, int? limit, AppDbContext db, ILogger<Program> logger) =>
        {
            var sw = Stopwatch.StartNew();
            var requestedLimit = Math.Clamp(limit ?? 50, 1, 200);
            var all = await db.Tasks.AsNoTracking().ToListAsync();

            var filtered = await db.Tasks
                .AsNoTracking()
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .Take(requestedLimit)
                .ToListAsync();

            sw.Stop();
            logger.LogInformation(
                "ListTasks completed userId={UserId} limit={Limit} count={Count} elapsedMs={ElapsedMs}",
                userId, requestedLimit, filtered.Count, sw.ElapsedMilliseconds);

            return Results.Ok(filtered);
        });

        group.MapPost("", async (HttpContext ctx, CreateTaskRequest req, AppDbContext db, ILogger<Program> logger) =>
        {
            //validate input params at start
            if (string.IsNullOrWhiteSpace(req.UserId) || string.IsNullOrWhiteSpace(req.Title))
            {
                logger.LogWarning("Invalid input detected. UserId={UserId}", req.UserId);
                return Results.BadRequest(new { message = string.Format("{0} and {1} are required", nameof(req.UserId), nameof(req.Title)) });
            }

            var clientTimestamp = ctx.Request.Headers["X-Client-Timestamp"].ToString();
            var hasTimestamp = !string.IsNullOrWhiteSpace(clientTimestamp);
            logger.LogInformation(
                "CreateTask request UserId={UserId} Title={Title} X-Client-Timestamp present={HasTimestamp} length={Length}",
                req?.UserId ?? "(null)", req?.Title ?? "(null)", hasTimestamp, clientTimestamp?.Length ?? 0);


            var createdAt = DateTime.TryParse(clientTimestamp, out var parsedTimestamp)
                ? parsedTimestamp.ToUniversalTime()
                : DateTime.UtcNow;


            var task = new TaskItem
            {
                UserId = req.UserId,
                Title = req.Title.Trim(),
                Status = "open",
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            };

            db.Tasks.Add(task);
            await db.SaveChangesAsync();

            return Results.Created($"/api/tasks/{task.Id}", task);
        });
    }
}

public record CreateTaskRequest(string UserId, string Title);
