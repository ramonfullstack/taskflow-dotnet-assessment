using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Tasks;
using TaskFlow.Domain.Users;

namespace TaskFlow.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task InitializeAsync(TaskFlowDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        if (await db.Users.AnyAsync(cancellationToken)) return;

        var user = new UserAccount("demo@taskflow.app", "Demo User", string.Empty);
        var hasher = new PasswordHasher<UserAccount>();
        user.SetPasswordHash(hasher.HashPassword(user, "TaskFlow123!"));
        await db.Users.AddAsync(user, cancellationToken);
        await db.Tasks.AddRangeAsync([
            new TaskItem("Prepare product launch", "Finalize the release checklist and align the team.", TaskState.InProgress, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)), user.Id),
            new TaskItem("Review Q4 roadmap", "Collect feedback from product and engineering.", TaskState.Todo, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), user.Id),
            new TaskItem("Publish onboarding guide", "Share the updated guide with new teammates.", TaskState.Done, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)), user.Id)
        ], cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
