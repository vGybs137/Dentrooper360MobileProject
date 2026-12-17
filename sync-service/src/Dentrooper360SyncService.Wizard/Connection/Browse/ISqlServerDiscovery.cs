namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal interface ISqlServerDiscovery
{
    IReadOnlyList<string> Discover();
}
