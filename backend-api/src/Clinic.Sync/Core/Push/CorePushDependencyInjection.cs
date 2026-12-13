using Clinic.Contracts.Sync.Core.Push;
using System.Reflection;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Orchestration;
using Clinic.Sync.Core.Push.Records;
using Clinic.Sync.Core.Push.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync.Core.Push;

public static class CorePushDependencyInjection
{
    public static IServiceCollection AddCorePushInfrastructure(
        this IServiceCollection services,
        Assembly repositoryAssembly)
    {
        services.AddScoped<IValidator<CorePushRequestPayload>, CorePushRequestPayloadValidator>();

        services.AddScoped<ICorePushSyncOrchestrator, CorePushSyncOrchestrator>();

        Dictionary<Type, Type> repositoryImplementations = DiscoverRepositoryImplementations(repositoryAssembly);

        foreach (CorePushTableDefinition tableDefinition in CorePushTableRegistry.TableDefinitions)
        {
            var payloadValidatorType = typeof(IValidator<>).MakeGenericType(tableDefinition.PayloadType);

            if (!typeof(ICorePushSyncTableHandler).IsAssignableFrom(tableDefinition.HandlerType))
            {
                throw new InvalidOperationException(
                    $"Handler type '{tableDefinition.HandlerType.Name}' for table '{tableDefinition.Definition.TableName}' must implement {nameof(ICorePushSyncTableHandler)}.");
            }

            if (!payloadValidatorType.IsAssignableFrom(tableDefinition.PayloadValidatorType))
            {
                throw new InvalidOperationException(
                    $"Validator type '{tableDefinition.PayloadValidatorType.Name}' for table '{tableDefinition.Definition.TableName}' must implement IValidator<{tableDefinition.PayloadType.Name}>.");
            }

            if (!tableDefinition.RepositoryType.IsGenericType ||
                tableDefinition.RepositoryType.GetGenericTypeDefinition() != typeof(ICorePushSyncTableRepository<>))
            {
                throw new InvalidOperationException(
                    $"Repository type '{tableDefinition.RepositoryType.Name}' for table '{tableDefinition.Definition.TableName}' must implement ICorePushSyncTableRepository<T>.");
            }

            services.AddScoped(typeof(ICorePushSyncTableHandler), tableDefinition.HandlerType);

            services.AddScoped(payloadValidatorType, tableDefinition.PayloadValidatorType);

            if (!repositoryImplementations.TryGetValue(tableDefinition.RepositoryType, out Type? implementationType))
            {
                throw new InvalidOperationException(
                    $"No repository implementation found for '{tableDefinition.RepositoryType.Name}' (table '{tableDefinition.Definition.TableName}').");
            }

            services.AddScoped(tableDefinition.RepositoryType, implementationType);
        }

        return services;
    }

    private static Dictionary<Type, Type> DiscoverRepositoryImplementations(Assembly repositoryAssembly)
    {
        return repositoryAssembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type
                .GetInterfaces()
                .Where(@interface =>
                    @interface.IsGenericType &&
                    @interface.GetGenericTypeDefinition() == typeof(ICorePushSyncTableRepository<>))
                .Select(@interface => (@interface, type)))
            .ToDictionary(pair => pair.@interface, pair => pair.type);
    }
}
