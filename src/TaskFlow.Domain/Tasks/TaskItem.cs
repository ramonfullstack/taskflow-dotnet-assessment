namespace TaskFlow.Domain.Tasks;

public sealed class TaskItem
{
    private TaskItem() { }

    public TaskItem(string title, string? description, TaskState status, DateOnly? dueDate, string userId)
    {
        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        Status = status;
        DueDate = dueDate;
        UserId = userId;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public TaskState Status { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(string title, string? description, TaskState status, DateOnly? dueDate)
    {
        Title = title;
        Description = description;
        Status = status;
        DueDate = dueDate;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
