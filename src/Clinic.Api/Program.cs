using Clinic.Application.Auth;
using Clinic.Infrastructure;
using Clinic.Infrastructure.Repositories.Sync.Core.Push;
using Clinic.Sync;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();

builder.Services.AddApplicationAuth(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddSyncInfrastructure(CorePushRepositoryAssembly.Value);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
