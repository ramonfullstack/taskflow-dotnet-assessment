using TaskFlow.Domain.Tasks;

namespace TaskFlow.Application.Tasks;

public interface ITaskRepository
{
    Task AddAsync(TaskItem item, CancellationToken cancellationToken);
    Task<TaskItem?> GetByIdAsync(Guid id, string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<TaskItem>> ListAsync(string userId, TaskState? status, string? search, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task DeleteAsync(TaskItem item, CancellationToken cancellationToken);
}
