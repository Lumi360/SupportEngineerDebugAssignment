using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace SupportEngineerChallenge.Tests;

public class TaskApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public TaskApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateTask_ShouldReturn201_WhenValid()
    {
        var client = _factory.CreateClient();

        var req = new { userId = "user-001", title = "Test task" };

        client.DefaultRequestHeaders.Add("X-Client-Timestamp", DateTime.UtcNow.ToString("O"));

        var res = await client.PostAsJsonAsync("/api/tasks", req);

        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateTask_ShouldReturn201_WhenTimestampHeaderMissing()
    {
        var client = _factory.CreateClient();

        var req = new { userId = "user-001", title = "Task without client timestamp" };

        var res = await client.PostAsJsonAsync("/api/tasks", req);

        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateTask_ShouldReturn400_WhenOneInputIsMissing()
    {
         var client = _factory.CreateClient();

        var req = new { userId = "user-001", title = string.Empty };

        var res = await client.PostAsJsonAsync("/api/tasks", req);

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ListTasks_ShouldReturnOnlyRequestedUser()
    {
        var client = _factory.CreateClient();

        var user1 = await client.GetFromJsonAsync<List<TaskDto>>("/api/tasks?userId=user-001&limit=50");
        user1.Should().NotBeNull();
        user1!.Should().OnlyContain(t => t.UserId == "user-001");
    }

    [Fact]
    public async Task ListTasks_ShouldRespectLimitAndReturnMostRecentFirst()
    {
        var client = _factory.CreateClient();
        var userId = $"test-{Guid.NewGuid():N}";

        client.DefaultRequestHeaders.Add("X-Client-Timestamp", "2024-01-01T00:00:00Z");
        await client.PostAsJsonAsync("/api/tasks", new { userId, title = "older" });
        client.DefaultRequestHeaders.Remove("X-Client-Timestamp");

        client.DefaultRequestHeaders.Add("X-Client-Timestamp", "2024-01-02T00:00:00Z");
        await client.PostAsJsonAsync("/api/tasks", new { userId, title = "newer" });

        var tasks = await client.GetFromJsonAsync<List<TaskDto>>($"/api/tasks?userId={userId}&limit=1");

        tasks.Should().NotBeNull();
        tasks!.Should().ContainSingle();
        tasks![0].Title.Should().Be("newer");
    }

    public record TaskDto(int Id, string UserId, string Title, string Status, DateTime CreatedAt, DateTime UpdatedAt);
}
