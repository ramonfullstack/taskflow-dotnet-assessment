using TaskFlow.Application.Tasks;
using TaskFlow.Domain.Tasks;

namespace TaskFlow.Application.Tests;

public sealed class TaskServiceTests
{
    [Fact]
    public async Task CreateAsync_trims_fields_and_assigns_owner()
    {
        var repository = new InMemoryTaskRepository();
        var service = new TaskService(repository);

        var created = await service.CreateAsync("user-1", new CreateTaskRequest(
            "  Prepare release  ", "  Review the checklist  ", TaskState.InProgress, null), default);

        Assert.Equal("Prepare release", created.Title);
        Assert.Equal("Review the checklist", created.Description);
        Assert.Equal(TaskState.InProgress, created.Status);
        Assert.Equal("user-1", created.UserId);
        Assert.Single(repository.Items);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ab")]
    public async Task CreateAsync_rejects_invalid_title(string title)
    {
        var service = new TaskService(new InMemoryTaskRepository());

        var exception = await Assert.ThrowsAsync<TaskValidationException>(() =>
            service.CreateAsync("user-1", new CreateTaskRequest(title, "Description", TaskState.Todo, null), default));

        Assert.Equal("title", exception.Field);
    }

    [Fact]
    public async Task CreateAsync_rejects_overlong_fields_and_undefined_status()
    {
        var service = new TaskService(new InMemoryTaskRepository());

        var titleError = await Assert.ThrowsAsync<TaskValidationException>(() => service.CreateAsync(
            "user-1", new CreateTaskRequest(new string('t', 121), null, TaskState.Todo, null), default));
        var descriptionError = await Assert.ThrowsAsync<TaskValidationException>(() => service.CreateAsync(
            "user-1", new CreateTaskRequest("Valid task", new string('d', 1001), TaskState.Todo, null), default));
        var statusError = await Assert.ThrowsAsync<TaskValidationException>(() => service.CreateAsync(
            "user-1", new CreateTaskRequest("Valid task", null, (TaskState)99, null), default));

        Assert.Equal("title", titleError.Field);
        Assert.Equal("description", descriptionError.Field);
        Assert.Equal("status", statusError.Field);
    }

    [Fact]
    public async Task GetByIdAsync_does_not_expose_another_users_task()
    {
        var repository = new InMemoryTaskRepository();
        var service = new TaskService(repository);
        var created = await service.CreateAsync("owner", new CreateTaskRequest(
            "Private task", null, TaskState.Todo, null), default);

        var result = await service.GetByIdAsync(created.Id, "intruder", default);

        Assert.Null(result);
    }

    [Fact]
    public async Task ListAsync_rejects_undefined_status_values()
    {
        var service = new TaskService(new InMemoryTaskRepository());

        var exception = await Assert.ThrowsAsync<TaskValidationException>(() =>
            service.ListAsync("user-1", (TaskState)99, null, default));

        Assert.Equal("status", exception.Field);
    }

    private sealed class InMemoryTaskRepository : ITaskRepository
    {
        public List<TaskItem> Items { get; } = [];

        public Task AddAsync(TaskItem item, CancellationToken cancellationToken)
        {
            Items.Add(item);
            return Task.CompletedTask;
        }

        public Task<TaskItem?> GetByIdAsync(Guid id, string userId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Id == id && item.UserId == userId));

        public Task<IReadOnlyList<TaskItem>> ListAsync(string userId, TaskState? status, string? search, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TaskItem>>(Items.Where(item => item.UserId == userId).ToList());

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task DeleteAsync(TaskItem item, CancellationToken cancellationToken)
        {
            Items.Remove(item);
            return Task.CompletedTask;
        }
    }
}
