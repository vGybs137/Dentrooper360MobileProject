using Dentrooper360SyncService.Wizard;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class CoreDatabasePageTests
{
    [Fact]
    public void Test_button_is_disabled_while_testing_and_next_requires_success()
    {
        RunOnStaThread(() =>
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var probe = new GatedOdbcProbe(OdbcProbeOutcome.Success("CoreDb"), gate);
            using var form = new SetupWizardForm(new SetupRequest(), new OdbcCoreDatabaseConnectionTester(probe));
            form.ShowCoreDatabasePageForTests();
            form.SetCoreDatabaseFieldsForTests("sql.example", "CoreDb", "admin", "secret");

            Assert.False(form.IsNextEnabledForTests);
            Assert.True(form.IsTestConnectionEnabledForTests);
            Assert.Equal("Connection status: Not tested", form.ConnectionStatusTextForTests);

            var test = form.TestConnectionForTests();
            PumpUntil(() => form.ConnectionStatusTextForTests == "Connection status: Testing");

            Assert.False(form.IsTestConnectionEnabledForTests);
            Assert.False(form.IsNextEnabledForTests);
            Assert.Equal("Connection status: Testing", form.ConnectionStatusTextForTests);

            gate.SetResult();
            PumpUntil(() => test.IsCompleted);

            Assert.Equal("Connection status: Success", form.ConnectionStatusTextForTests);
            Assert.True(form.IsTestConnectionEnabledForTests);
            Assert.True(form.IsNextEnabledForTests);
        });
    }

    [Fact]
    public void Failure_message_is_shown_and_next_stays_disabled()
    {
        RunOnStaThread(() =>
        {
            var probe = new GatedOdbcProbe(OdbcProbeOutcome.Failed("28000", 18456, "Login failed"), gate: null);
            using var form = new SetupWizardForm(new SetupRequest(), new OdbcCoreDatabaseConnectionTester(probe));
            form.ShowCoreDatabasePageForTests();
            form.SetCoreDatabaseFieldsForTests("sql.example", "CoreDb", "admin", "wrong");

            var test = form.TestConnectionForTests();
            PumpUntil(() => test.IsCompleted);

            Assert.Equal("Connection status: Failed", form.ConnectionStatusTextForTests);
            Assert.Equal(OdbcConnectionTestInterpreter.InvalidCredentialsMessage, form.ErrorTextForTests);
            Assert.False(form.IsNextEnabledForTests);
            Assert.True(form.IsTestConnectionEnabledForTests);
        });
    }

    [Fact]
    public void Changing_the_database_after_success_requires_another_test()
    {
        RunOnStaThread(() =>
        {
            var probe = new GatedOdbcProbe(OdbcProbeOutcome.Success("CoreDb"), gate: null);
            using var form = new SetupWizardForm(new SetupRequest(), new OdbcCoreDatabaseConnectionTester(probe));
            form.ShowCoreDatabasePageForTests();
            form.SetCoreDatabaseFieldsForTests("sql.example", "CoreDb", "admin", "secret");
            var test = form.TestConnectionForTests();
            PumpUntil(() => test.IsCompleted);
            Assert.True(form.IsNextEnabledForTests);

            form.SetCoreDatabaseFieldsForTests("sql.example", "OtherDb", "admin", "secret");

            Assert.Equal("Connection status: Not tested", form.ConnectionStatusTextForTests);
            Assert.False(form.IsNextEnabledForTests);
        });
    }

    private static void PumpUntil(Func<bool> condition)
    {
        var started = DateTime.UtcNow;
        while (!condition())
        {
            if (DateTime.UtcNow - started > TimeSpan.FromSeconds(5))
            {
                throw new TimeoutException("The wizard did not reach the expected state.");
            }

            System.Windows.Forms.Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null)
        {
            throw error;
        }
    }

    private sealed class GatedOdbcProbe : IOdbcSqlProbe
    {
        private readonly OdbcProbeOutcome _outcome;
        private readonly TaskCompletionSource? _gate;

        public GatedOdbcProbe(OdbcProbeOutcome outcome, TaskCompletionSource? gate)
        {
            _outcome = outcome;
            _gate = gate;
        }

        public bool IsDriverInstalled => true;

        public OdbcProbeOutcome Execute(CoreDatabaseConfiguration configuration)
        {
            _gate?.Task.GetAwaiter().GetResult();
            return _outcome;
        }
    }
}
