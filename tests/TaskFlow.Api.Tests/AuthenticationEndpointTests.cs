using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskFlow.Api.Tests;

public sealed class AuthenticationEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public AuthenticationEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Protected_endpoint_returns_unauthorized_without_token()
    {
        var response = await _client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_is_public()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task User_can_register_login_and_manage_only_their_tasks()
    {
        var email = $"review-{Guid.NewGuid():N}@example.test";
        var registration = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            displayName = "Review User",
            password = "ReviewPass8"
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var duplicateRegistration = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = email.ToUpperInvariant(),
            displayName = "Duplicate User",
            password = "ReviewPass9"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateRegistration.StatusCode);

        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = "ReviewPass8" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var session = await login.Content.ReadFromJsonAsync<AuthPayload>();
        Assert.NotNull(session);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        var profile = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);

        var missingStatus = await _client.PostAsJsonAsync("/api/tasks", new
        {
            title = "Task missing status",
            description = "Status is required"
        });
        Assert.Equal(HttpStatusCode.BadRequest, missingStatus.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync("/api/tasks?status=99")).StatusCode);

        var created = await _client.PostAsJsonAsync("/api/tasks", new
        {
            title = "Review the assessment",
            description = "Exercise the complete user flow",
            status = "Todo",
            dueDate = (DateOnly?)null
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var task = await created.Content.ReadFromJsonAsync<TaskPayload>();
        Assert.NotNull(task);
        Assert.Equal(session.User.Id, task.UserId);

        var list = await _client.GetFromJsonAsync<TaskPayload[]>("/api/tasks");
        Assert.Contains(list!, item => item.Id == task.Id);

        var demoLogin = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "demo@taskflow.app",
            password = "TaskFlow123!"
        });
        var demoSession = await demoLogin.Content.ReadFromJsonAsync<AuthPayload>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", demoSession!.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/tasks/{task.Id}")).StatusCode);
        var demoTasks = await _client.GetFromJsonAsync<TaskPayload[]>("/api/tasks");
        Assert.DoesNotContain(demoTasks!, item => item.Id == task.Id);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        var updated = await _client.PutAsJsonAsync($"/api/tasks/{task.Id}", new
        {
            title = "Assessment reviewed",
            description = "The task was updated",
            status = "Done",
            dueDate = (DateOnly?)null
        });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedTask = await updated.Content.ReadFromJsonAsync<TaskPayload>();
        Assert.Equal("Done", updatedTask!.Status);

        var deletion = await _client.DeleteAsync($"/api/tasks/{task.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/tasks/{task.Id}")).StatusCode);
    }

    [Fact]
    public async Task Login_rejects_invalid_credentials()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "demo@taskflow.app",
            password = "not-the-demo-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed record AuthPayload(string AccessToken, UserPayload User);
    private sealed record UserPayload(string Id, string Email, string DisplayName);
    private sealed record TaskPayload(Guid Id, string Title, string Status, string UserId);
}
