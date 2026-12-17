namespace Dentrooper360SyncService.Wizard.Presentation.Session;

internal sealed class CoreDatabaseConfigurationSession
{
    private readonly ICoreDatabaseConnectionTester _tester;
    private readonly Action<string>? _log;
    private int _generation;
    private int _inFlight;
    private CoreDatabaseConfiguration? _pending;
    private CoreDatabaseConfiguration? _accepted;

    public CoreDatabaseConfigurationSession(ICoreDatabaseConnectionTester tester, Action<string>? log = null)
    {
        _tester = tester;
        _log = log;
    }

    public CoreDatabaseConnectionTestStatus Status { get; private set; } = CoreDatabaseConnectionTestStatus.NotTested;

    public string StatusText { get; private set; } = "Not tested";

    public string? FailureMessage { get; private set; }

    public bool CanTest => _inFlight == 0;

    public bool CanContinue(CoreDatabaseConfiguration current) =>
        Status == CoreDatabaseConnectionTestStatus.Succeeded && _accepted is not null && _accepted.Value.Equals(current);

    public void OnFieldsChanged(CoreDatabaseConfiguration current)
    {
        var tested = _pending ?? _accepted;
        if (tested is null || tested.Value.Equals(current))
        {
            return;
        }

        _generation++;
        _pending = null;
        _accepted = null;
        Status = CoreDatabaseConnectionTestStatus.NotTested;
        StatusText = "Not tested";
        FailureMessage = null;
    }

    public async Task TestAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (_inFlight > 0)
        {
            return;
        }

        if (!SetupValidation.TryValidateCoreDatabase(configuration, out var validationError))
        {
            Status = CoreDatabaseConnectionTestStatus.Failed;
            StatusText = "Failed";
            FailureMessage = validationError;
            _accepted = null;
            _pending = null;
            return;
        }

        var generation = ++_generation;
        _inFlight++;
        _pending = configuration;
        _accepted = null;
        Status = CoreDatabaseConnectionTestStatus.Testing;
        StatusText = "Testing";
        FailureMessage = null;
        try
        {
            var result = await _tester.TestAsync(configuration, cancellationToken).ConfigureAwait(true);
            if (generation != _generation)
            {
                return;
            }

            if (result.Succeeded)
            {
                Status = CoreDatabaseConnectionTestStatus.Succeeded;
                StatusText = "Success";
                FailureMessage = null;
                _accepted = configuration;
                _pending = null;
                return;
            }

            Status = CoreDatabaseConnectionTestStatus.Failed;
            StatusText = "Failed";
            FailureMessage = result.Message;
            _accepted = null;
            _pending = null;
            if (!string.IsNullOrWhiteSpace(result.SafeDetail))
            {
                _log?.Invoke(result.SafeDetail);
            }
        }
        finally
        {
            _inFlight--;
        }
    }
}
