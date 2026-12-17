using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.State;
using Dentrooper360SyncService.Sync.Registry;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class FileCoreFirstSyncStateStoreTests
{
    [Fact]
    public void Write_replaces_the_state_file_and_keeps_a_backup()
    {
        var directory = Directory.CreateTempSubdirectory("first-sync-state-");
        try
        {
            var registration = Registration(directory.FullName);
            var store = new FileCoreFirstSyncStateStore();
            store.Write(registration, new CoreFirstSyncState
            {
                Status = CoreFirstSyncStatus.InProgress,
                LastTable = "persons",
                LastKey = "10",
            });
            store.Write(registration, new CoreFirstSyncState
            {
                Status = CoreFirstSyncStatus.InProgress,
                LastTable = "persons",
                LastKey = "20",
                LookupsAcknowledged = true,
            });

            var state = store.Read(registration);

            Assert.Equal("20", state.LastKey);
            Assert.True(state.LookupsAcknowledged);
            Assert.True(File.Exists(Path.Combine(directory.FullName, "first-sync.state.json.bak")));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Unreadable_state_keeps_the_backup_checkpoint_and_does_not_restart()
    {
        var directory = Directory.CreateTempSubdirectory("first-sync-state-");
        try
        {
            var registration = Registration(directory.FullName);
            var store = new FileCoreFirstSyncStateStore();
            store.Write(registration, new CoreFirstSyncState
            {
                Status = CoreFirstSyncStatus.InProgress,
                LastTable = "patients",
                LastKey = "400",
                LookupsAcknowledged = true,
            });
            store.Write(registration, new CoreFirstSyncState
            {
                Status = CoreFirstSyncStatus.InProgress,
                LastTable = "patients",
                LastKey = "500",
                LookupsAcknowledged = true,
            });
            File.WriteAllText(Path.Combine(directory.FullName, "first-sync.state.json"), "{");

            var state = store.Read(registration);

            Assert.Equal(CoreFirstSyncStatus.Failed, state.Status);
            Assert.Equal("patients", state.LastTable);
            Assert.Equal("400", state.LastKey);
            Assert.Equal("FIRST_SYNC_STATE_UNREADABLE", state.LastError);
            Assert.False(state.Blocked);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Unreadable_state_without_a_backup_is_blocked()
    {
        var directory = Directory.CreateTempSubdirectory("first-sync-state-");
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "first-sync.state.json"), "{");
            var store = new FileCoreFirstSyncStateStore();

            var state = store.Read(Registration(directory.FullName));

            Assert.True(state.Blocked);
            Assert.Equal(CoreFirstSyncStatus.Failed, state.Status);
            Assert.Equal("FIRST_SYNC_STATE_UNREADABLE", state.LastError);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static TenantRegistration Registration(string directory) => new(
        "3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73",
        "branch",
        Enabled: true,
        directory,
        "sql",
        "db",
        "login",
        null);
}
