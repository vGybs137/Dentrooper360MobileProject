using Dentrooper360SyncService;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Cryptography;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Licensing.Reader;
using Dentrooper360SyncService.Licensing.Validator;
using Microsoft.Extensions.Hosting.WindowsServices;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Dentrooper360SyncService";
});

builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton<ITripleDesCipher, TripleDesCipher>();
builder.Services.AddSingleton<CoreDatabase>();
builder.Services.AddSingleton<ServiceDeployment>();
builder.Services.AddSingleton<IServerDate, ServerDate>();
builder.Services.AddSingleton<ILicenseDataReader, LicenseDataReader>();
builder.Services.AddSingleton<IClientLicenseValidator, ClientLicenseValidator>();

var host = builder.Build();
host.Run();
