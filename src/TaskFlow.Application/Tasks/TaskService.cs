using TaskFlow.Domain.Tasks;

namespace TaskFlow.Application.Tasks;

public sealed record CreateTaskRequest(string Title, string? Description, TaskState Status, DateOnly? DueDate);
public sealed record UpdateTaskRequest(string Title, string? Description, TaskState Status, DateOnly? DueDate);

public sealed class TaskValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}

public sealed class TaskService(ITaskRepository repository)
{
    public async Task<TaskItem> CreateAsync(string userId, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var (title, description) = Validate(request.Title, request.Description, request.Status);
        var item = new TaskItem(title, description, request.Status, request.DueDate, userId);
        await repository.AddAsync(item, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return item;
    }

    public Task<TaskItem?> GetByIdAsync(Guid id, string userId, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(id, userId, cancellationToken);

    public Task<IReadOnlyList<TaskItem>> ListAsync(string userId, TaskState? status, string? search, CancellationToken cancellationToken)
    {
        if (status.HasValue && !Enum.IsDefined(status.Value))
            throw new TaskValidationException("status", "Status must be Todo, InProgress, or Done.");
        return repository.ListAsync(userId, status, string.IsNullOrWhiteSpace(search) ? null : search.Trim(), cancellationToken);
    }

    public async Task<TaskItem?> UpdateAsync(Guid id, string userId, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var item = await repository.GetByIdAsync(id, userId, cancellationToken);
        if (item is null) return null;
        var (title, description) = Validate(request.Title, request.Description, request.Status);
        item.Update(title, description, request.Status, request.DueDate);
        await repository.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken cancellationToken)
    {
        var item = await repository.GetByIdAsync(id, userId, cancellationToken);
        if (item is null) return false;
        await repository.DeleteAsync(item, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static (string Title, string? Description) Validate(string title, string? description, TaskState status)
    {
        var cleanTitle = title?.Trim() ?? string.Empty;
        if (cleanTitle.Length is < 3 or > 120)
            throw new TaskValidationException("title", "Title must contain between 3 and 120 characters.");
        var cleanDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (cleanDescription?.Length > 1000)
            throw new TaskValidationException("description", "Description cannot exceed 1000 characters.");
        if (!Enum.IsDefined(status))
            throw new TaskValidationException("status", "Status must be Todo, InProgress, or Done.");
        return (cleanTitle, cleanDescription);
    }
}
