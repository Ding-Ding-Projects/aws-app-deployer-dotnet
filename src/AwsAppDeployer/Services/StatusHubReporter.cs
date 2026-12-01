using StatusHub;

namespace AwsAppDeployer.Services;

public sealed class StatusHubReporter : IDisposable
{
    private readonly string _repositoryPath;
    private readonly string _sourceBranch;
    private StatusHubClient? _client;
    private bool _finished;
    private bool _notConfigured;

    public StatusHubReporter(string repositoryPath, string sourceBranch)
    {
        _repositoryPath = repositoryPath;
        _sourceBranch = string.IsNullOrWhiteSpace(sourceBranch) ? "unavailable" : sourceBranch;
    }

    public event Action<string>? ReplyReceived;

    public string State
    {
        get
        {
            if (_client is null) return _notConfigured ? "Not configured" : "Starting";
            return _client.Degraded || string.IsNullOrWhiteSpace(_client.LastSuccessAt) ? "Unavailable" : "Connected";
        }
    }

    public string Detail
    {
        get
        {
            if (_client is null)
                return _notConfigured
                    ? "Status reporting is disabled until STATUS_HUB_URL is configured in the trusted process environment."
                    : "Status reporting is starting.";
            return _client.Degraded || string.IsNullOrWhiteSpace(_client.LastSuccessAt)
                ? "Status reporting is unavailable or is not configured. The deployment workspace remains usable."
                : $"Last accepted update: {_client.LastSuccessAt}";
        }
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_client is not null) return;
        var baseUrl = Environment.GetEnvironmentVariable("STATUS_HUB_URL");
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            _notConfigured = true;
            return;
        }
        var options = new StatusHubClientOptions
        {
            SessionId = $"aws-app-deployer-{Guid.NewGuid():N}",
            BaseUrl = baseUrl
        };

        _client = await StatusHubClient.CreateAsync(options, cancellationToken).ConfigureAwait(false);
        await ReportAsync("Deployment workspace opened.", "Ready for account verification.", cancellationToken).ConfigureAwait(false);
    }

    public async Task ReportAsync(string summary, string currentStep, CancellationToken cancellationToken = default)
    {
        if (_client is null || _finished) return;
        try
        {
            var checkpoint = await _client.PollAtCheckpointAsync(new StatusHubSessionPatch
            {
                Title = "AWS App Deployer",
                Repository = "Ding-Ding-Projects/aws-app-deployer-dotnet",
                Branch = _sourceBranch,
                Status = "running",
                Summary = summary,
                Machine = StatusHubWorktrees.MachineLabel(),
                Worktrees = StatusHubWorktrees.Collect(_repositoryPath),
                Progress = new StatusHubProgressInput
                {
                    State = "running",
                    CurrentStep = currentStep,
                    NextStep = "Continue in the deployment workspace"
                }
            }, cancellationToken).ConfigureAwait(false);

            var replies = checkpoint.Data?.Replies?.Data?.Items;
            if (replies is null) return;
            foreach (var reply in replies)
            {
                if (!string.IsNullOrWhiteSpace(reply.Text)) ReplyReceived?.Invoke(reply.Text);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Cancellation belongs to the caller. The client retains its last truthful state.
        }
        catch
        {
            // Hub communication is supplementary to the deployment operation.
            // The client records degraded transport state without exposing credentials.
        }
    }

    public void FinishBeforeClose()
    {
        if (_client is null || _finished) return;
        _finished = true;
        try
        {
            _client.FinishAsync("waiting", new StatusHubSessionPatch
            {
                Title = "AWS App Deployer",
                Repository = "Ding-Ding-Projects/aws-app-deployer-dotnet",
                Branch = _sourceBranch,
                Summary = "The desktop workspace closed.",
                Machine = StatusHubWorktrees.MachineLabel(),
                Worktrees = StatusHubWorktrees.Collect(_repositoryPath)
            }).GetAwaiter().GetResult();
        }
        catch
        {
            // The client enforces its own bounded finish deadline and never logs a credential.
        }
    }

    public void Dispose()
    {
        FinishBeforeClose();
        _client?.Dispose();
    }
}
