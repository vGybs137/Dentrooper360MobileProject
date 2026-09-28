using Dentrooper360SyncService;
using Dentrooper360SyncService.Cryptography;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Licensing;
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
builder.Services.AddSingleton<ServerDate>();
builder.Services.AddSingleton<LicenseDataReader>();
builder.Services.AddSingleton<IClientLicenseValidator, ClientLicenseValidator>();
builder.Services.AddSingleton<UserLicenseActivation>();

var host = builder.Build();
host.Run();
