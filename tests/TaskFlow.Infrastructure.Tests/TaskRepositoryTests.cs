using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Auth;
using TaskFlow.Domain.Tasks;
using TaskFlow.Domain.Users;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Infrastructure.Tests;

public sealed class TaskRepositoryTests
{
    [Fact]
    public async Task ListAsync_filters_by_owner_and_status_and_search()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>().UseSqlite(connection).Options;
        await using var db = new TaskFlowDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var firstUser = new UserAccount("first@example.test", "First User", "hash");
        var secondUser = new UserAccount("second@example.test", "Second User", "hash");
        await db.Users.AddRangeAsync(firstUser, secondUser);
        await db.SaveChangesAsync();
        await db.Tasks.AddRangeAsync(
            new TaskItem("Release plan", "Prepare release notes", TaskState.Todo, null, firstUser.Id),
            new TaskItem("Done task", "Completed item", TaskState.Done, null, firstUser.Id),
            new TaskItem("Other user's release", "Private task", TaskState.Todo, null, secondUser.Id));
        await db.SaveChangesAsync();

        var result = await new TaskRepository(db).ListAsync(firstUser.Id, TaskState.Todo, "release", default);

        var task = Assert.Single(result);
        Assert.Equal("Release plan", task.Title);
        Assert.Equal(firstUser.Id, task.UserId);
    }

    [Fact]
    public async Task GetByIdAsync_scopes_lookup_to_owner()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>().UseSqlite(connection).Options;
        await using var db = new TaskFlowDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var owner = new UserAccount("owner@example.test", "Owner", "hash");
        await db.Users.AddAsync(owner);
        var item = new TaskItem("Private task", null, TaskState.Todo, null, owner.Id);
        await db.Tasks.AddAsync(item);
        await db.SaveChangesAsync();

        var result = await new TaskRepository(db).GetByIdAsync(item.Id, "another-user", default);

        Assert.Null(result);
    }

    [Fact]
    public async Task UserRepository_translates_unique_email_constraint_to_conflict_exception()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>().UseSqlite(connection).Options;
        await using var db = new TaskFlowDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var repository = new UserRepository(db);
        await repository.AddAsync(new UserAccount("duplicate@example.test", "First", "hash"), default);

        await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() =>
            repository.AddAsync(new UserAccount("duplicate@example.test", "Second", "hash"), default));
    }
}
