using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Tasks;
using TaskFlow.Domain.Tasks;

namespace TaskFlow.Infrastructure.Persistence;

public sealed class TaskRepository(TaskFlowDbContext db) : ITaskRepository
{
    public async Task AddAsync(TaskItem item, CancellationToken cancellationToken) =>
        await db.Tasks.AddAsync(item, cancellationToken);

    public Task<TaskItem?> GetByIdAsync(Guid id, string userId, CancellationToken cancellationToken) =>
        db.Tasks.SingleOrDefaultAsync(task => task.Id == id && task.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<TaskItem>> ListAsync(string userId, TaskState? status, string? search, CancellationToken cancellationToken)
    {
        var query = db.Tasks.AsNoTracking().Where(task => task.UserId == userId);
        if (status.HasValue) query = query.Where(task => task.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(task => task.Title.Contains(search) || (task.Description != null && task.Description.Contains(search)));
        return await query.OrderBy(task => task.DueDate == null).ThenBy(task => task.DueDate).ThenByDescending(task => task.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public Task DeleteAsync(TaskItem item, CancellationToken cancellationToken)
    {
        db.Tasks.Remove(item);
        return Task.CompletedTask;
    }
}
