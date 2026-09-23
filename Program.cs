using Dentrooper360SyncService;
using Microsoft.Extensions.Hosting.WindowsServices;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Dentrooper360SyncService";
});

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
