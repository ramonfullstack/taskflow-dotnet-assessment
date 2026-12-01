using TaskFlow.Api;
using TaskFlow.Application;
using TaskFlow.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();
app.UseTaskFlowApi();
app.MapTaskFlowEndpoints();

await app.Services.MigrateDatabaseAsync();

app.Run();

public partial class Program;
