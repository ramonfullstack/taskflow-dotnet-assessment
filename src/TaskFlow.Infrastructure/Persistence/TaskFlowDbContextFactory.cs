using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskFlow.Infrastructure.Persistence;

public sealed class TaskFlowDbContextFactory : IDesignTimeDbContextFactory<TaskFlowDbContext>
{
    public TaskFlowDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseSqlite("Data Source=taskflow.db")
            .Options;
        return new TaskFlowDbContext(options);
    }
}
