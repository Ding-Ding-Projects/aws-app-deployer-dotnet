using System.IO;
using System.ComponentModel;
using System.Reflection;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using Amazon.SecurityToken.Model;
using AwsAppDeployer.Models;
using AwsAppDeployer.Services;
using Microsoft.Win32;
using StatusHub;

namespace AwsAppDeployer;

public partial class MainWindow : Window
{
    private readonly EcrPublisher _publisher = new(new DockerCli());
    private readonly LoadBalancedStack _stack = new();
    private readonly DeploymentCatalog _deploymentCatalog = new();
    private readonly StatusHubReporter _statusHub;
    private CancellationTokenSource? _operationCancellation;
    private string? _verifiedImageUri;

    public MainWindow()
    {
        InitializeComponent();
        LoadProfiles();
        TopbarRegion.Text = RegionBox.Text.Trim();
        var sourceBranch = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(attribute => attribute.Key == "SourceBranch")?.Value ?? "unavailable";
        _statusHub = new StatusHubReporter(FindRepositoryRoot(), sourceBranch);
        _statusHub.ReplyReceived += message => Dispatcher.BeginInvoke(() => AppendLog($"Status Hub reply received: {message}"));
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";
        var buildTimeText = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(attribute => attribute.Key == "BuildTimeUtc")?.Value;
        var buildTime = DateTimeOffset.TryParse(buildTimeText, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
            out var buildInstant)
            ? buildInstant.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz", System.Globalization.CultureInfo.InvariantCulture)
            : "Build time unavailable";
        var sourceCommit = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(attribute => attribute.Key == "SourceCommit")?.Value;
        var source = string.IsNullOrWhiteSpace(sourceCommit) ? "Source unavailable" : $"Source {sourceCommit}";
        BuildStamp.Text = $"Version {version}\nUpdated {buildTime}\n{source}";
    }

    private void LoadProfiles()
    {
        var selected = ProfileBox.Text;
        ProfileBox.ItemsSource = AwsSession.GetProfiles();
        if (!string.IsNullOrWhiteSpace(selected)) ProfileBox.Text = selected;
        else ProfileBox.SelectedItem = null;
    }

    private async void VerifyAccess_Click(object sender, RoutedEventArgs e)
    {
        await RunOperationAsync("Checking AWS access", async token =>
        {
            var session = GetSession();
            using var sts = session.CreateStsClient();
            var identity = await sts.GetCallerIdentityAsync(new GetCallerIdentityRequest(), token);
            WorkspaceIdentity.Text = $"{identity.Account}\n{identity.Arn}";
            AppendLog($"Verified account {identity.Account} in {session.RegionName}.");
            OperationState.Text = $"Account verified in {session.RegionName}.";
            SetStatus("Account verified", true);
            QueueStatusHubUpdate("AWS access verification completed.", "Access verified");
        });
    }

    private void BrowseBuildContext_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose a folder that contains a Dockerfile", Multiselect = false };
        if (dialog.ShowDialog(this) == true) BuildContextBox.Text = dialog.FolderName;
    }

    private async void PublishImage_Click(object sender, RoutedEventArgs e)
    {
        await RunOperationAsync("Publishing image to ECR", async token =>
        {
            var image = await _publisher.PublishAsync(GetSession(), RepositoryBox.Text, ImageTagBox.Text,
                BuildContextBox.Text, SourceImageBox.Text, AppendLog, token);
            _verifiedImageUri = image;
            ImageUriBox.Text = image;
            AppendLog("ECR push completed. The image is ready for deployment review.");
            OperationState.Text = $"Image published: {image}";
            SetStatus("Image published", true);
            QueueStatusHubUpdate("Image publishing completed.", "Image published");
        });
    }

    private async void ReviewDeployment_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_verifiedImageUri))
        {
            MessageBox.Show(this, "Publish an image to ECR first. The deployment uses the image produced by the last successful publish operation.", "Image required", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        DeploymentPlan plan;
        try
        {
            plan = MakePlan(_verifiedImageUri);
            plan.ValidateForDeployment();
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
            return;
        }

        var protocolNote = string.IsNullOrWhiteSpace(plan.TlsCertificateArn)
            ? "No certificate was supplied, so the endpoint will use HTTP."
            : "The supplied ACM certificate enables HTTPS and redirects HTTP to HTTPS.";
        var message = $"A new CloudFormation stack will create an internet-facing load balancer and Fargate tasks in private subnets. It also creates an ECS cluster, execution role, security groups, target group, listener, task definition, and log group. Stack termination protection will be enabled.\n\n{protocolNote}\n\nAWS charges may apply for the load balancer, running tasks, logs, and network egress. Private subnet routes must provide NAT or ECR VPC endpoint access. No existing stack will be updated or deleted.\n\nCreate stack '{plan.StackName}' in {RegionBox.Text.Trim()}?";
        if (MessageBox.Show(this, message, "Review billable AWS resources", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        await RunOperationAsync("Creating AWS deployment", async token =>
        {
            var session = GetSession();
            var result = await _stack.CreateAsync(session, plan, AppendLog, token);
            try
            {
                await _deploymentCatalog.SaveAsync(new ManagedDeployment(
                    result.CloudFormationStackId,
                    plan.ProjectName,
                    session.ProfileName,
                    session.RegionName,
                    result.StackName,
                    plan.ProjectName,
                    plan.ImageUri,
                    plan.ContainerPort,
                    plan.HealthCheckPath,
                    plan.VpcId,
                    plan.PublicSubnetIds.ToArray(),
                    plan.PrivateSubnetIds.ToArray(),
                    plan.TlsCertificateArn,
                    result.ServiceUrl,
                    result.EcsClusterName,
                    result.EcsServiceName,
                    result.TargetGroupArn,
                    result.DesiredTaskCount,
                    result.RunningTaskCount,
                    result.HealthyTargetCount,
                    result.ApplicationHealthStatusCode,
                    result.VerifiedAtUtc), token);
                await RefreshDeploymentCatalogAsync(token);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                AppendLog($"Service health was verified, but local deployment history could not be saved: {exception.Message}");
            }
            AppendLog($"Service health verified: {result.RunningTaskCount}/{result.DesiredTaskCount} tasks running, {result.HealthyTargetCount} healthy targets, HTTP {result.ApplicationHealthStatusCode}.");
            SetStatus("Service healthy", true);
            OperationState.Text = $"Verified endpoint: {result.ServiceUrl}";
            QueueStatusHubUpdate("Service deployment and health checks completed.", "Service healthy");
            MessageBox.Show(this,
                $"The service is responding through its load balancer.\n\nEndpoint: {result.ServiceUrl}\nHealthy targets: {result.HealthyTargetCount}/{result.DesiredTaskCount}\nHealth response: HTTP {result.ApplicationHealthStatusCode}\nVerified at: {result.VerifiedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss zzz}",
                "Service health verified", MessageBoxButton.OK, MessageBoxImage.Information);
        });
    }

    private DeploymentPlan MakePlan(string imageUri)
    {
        var projectName = ProjectNameBox.Text.Trim().ToLowerInvariant();
        if (!int.TryParse(ContainerPortBox.Text, out var port)) throw new InvalidOperationException("Enter a numeric container port.");
        return new DeploymentPlan($"{projectName}-service", projectName, imageUri, port,
            string.IsNullOrWhiteSpace(HealthPathBox.Text) ? "/" : HealthPathBox.Text.Trim(), VpcBox.Text.Trim(),
            SplitSubnetIds(PublicSubnetsBox.Text), SplitSubnetIds(PrivateSubnetsBox.Text), CertificateBox.Text.Trim());
    }

    private static IReadOnlyList<string> SplitSubnetIds(string value) => value
        .Split([',', ';', '\r', '\n', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    private AwsSession GetSession() => AwsSession.Open(ProfileBox.Text, RegionBox.Text);

    private async Task RunOperationAsync(string label, Func<CancellationToken, Task> operation)
    {
        if (_operationCancellation is not null) return;
        _operationCancellation = new CancellationTokenSource();
        SetBusy(true, label);
        AppendLog($"[{DateTimeOffset.Now:HH:mm:ss}] {label}.");
        QueueStatusHubUpdate($"{label} started.", label);
        try
        {
            await operation(_operationCancellation.Token);
        }
        catch (OperationCanceledException)
        {
            SetStatus("Cancelled", false);
            OperationState.Text = "The local operation was cancelled. A CloudFormation stack may continue in AWS if stack creation had already started. Inspect it before retrying.";
            AppendLog("Operation cancelled. Verify AWS stack state before retrying.");
            QueueStatusHubUpdate("The current operation was cancelled.", "Operation cancelled");
        }
        catch (Exception exception)
        {
            var message = exception.GetBaseException().Message;
            SetStatus("Needs attention", false);
            OperationState.Text = message;
            AppendLog($"Operation stopped: {message}");
            QueueStatusHubUpdate("The current operation did not complete.", "Needs attention");
            ShowError(message);
        }
        finally
        {
            _operationCancellation.Dispose();
            _operationCancellation = null;
            SetBusy(false, string.Empty);
        }
    }

    private void SetBusy(bool busy, string label)
    {
        CancelButton.IsEnabled = busy;
        DeploymentInputs.IsEnabled = !busy;
        DeployButton.IsEnabled = !busy;
        ProfileBox.IsEnabled = !busy;
        RegionBox.IsEnabled = !busy;
        if (busy) SetStatus(label, false);
    }

    private void SetStatus(string label, bool success)
    {
        StatusPill.Text = label;
        StatusPill.Foreground = success ? Brushes.DarkGreen : new SolidColorBrush(Color.FromRgb(139, 86, 18));
        StatusPillBorder.Background = success
            ? new SolidColorBrush(Color.FromRgb(230, 244, 235))
            : new SolidColorBrush(Color.FromRgb(255, 241, 214));
    }

    private void RegionBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        TopbarRegion.Text = string.IsNullOrWhiteSpace(RegionBox.Text) ? "Region not set" : RegionBox.Text.Trim();
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshDeploymentCatalogAsync();
        await _statusHub.InitializeAsync();
        UpdateStatusHubSurface();
        QueueStatusHubUpdate("Deployment workspace opened.", "Ready for account verification");
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        _statusHub.FinishBeforeClose();
        _statusHub.Dispose();
    }

    private async void RefreshStatusHub_Click(object sender, RoutedEventArgs e)
    {
        HubStateText.Text = "Checking";
        HubDetailText.Text = "Checking the configured Status Hub connection.";
        await _statusHub.InitializeAsync();
        await _statusHub.ReportAsync("Status Hub connection refreshed.", "Checking connection");
        UpdateStatusHubSurface();
    }

    private async void RefreshDeployments_Click(object sender, RoutedEventArgs e) => await RefreshDeploymentCatalogAsync();

    private async Task RefreshDeploymentCatalogAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var deployments = await _deploymentCatalog.LoadAsync(cancellationToken);
            DeploymentList.ItemsSource = deployments;
            CatalogState.Text = deployments.Count == 0
                ? "No locally recorded deployments yet. A deployment appears here only after the application health check succeeds."
                : $"{deployments.Count} deployment record(s). Health reflects the last successful endpoint check at the recorded time; refresh does not query AWS. Use Deploy to perform a new live health check.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            CatalogState.Text = "Local deployment history could not be read. Existing catalog data was left unchanged.";
            AppendLog($"Deployment history unavailable: {exception.Message}");
        }
    }

    private void OpenDeployment_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string url } || !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            ShowError("The saved service address is not a valid HTTP or HTTPS URL.");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            ShowError($"The service address could not be opened: {exception.Message}");
        }
    }

    private async void CheckDeploymentHealth_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: ManagedDeployment deployment }) return;
        await RunOperationAsync($"Checking {deployment.DisplayName}", async token =>
        {
            var result = await _stack.CheckHealthAsync(
                AwsSession.Open(deployment.ProfileName, deployment.Region),
                deployment,
                token);
            await _deploymentCatalog.SaveAsync(deployment with
            {
                DesiredTaskCount = result.DesiredTaskCount,
                RunningTaskCount = result.RunningTaskCount,
                HealthyTargetCount = result.HealthyTargetCount,
                ApplicationHealthStatusCode = result.ApplicationHealthStatusCode,
                VerifiedAtUtc = result.VerifiedAtUtc
            }, token);
            await RefreshDeploymentCatalogAsync(token);
            AppendLog($"Live service health verified: {result.RunningTaskCount}/{result.DesiredTaskCount} tasks running, {result.HealthyTargetCount} healthy targets, HTTP {result.ApplicationHealthStatusCode}.");
            OperationState.Text = $"Live health verified at {result.VerifiedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss zzz}.";
            SetStatus("Service healthy", true);
            QueueStatusHubUpdate("Live service health check completed.", "Service healthy");
        });
    }

    private async void QueueStatusHubUpdate(string summary, string currentStep)
    {
        await _statusHub.ReportAsync(summary, currentStep);
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        _ = Dispatcher.BeginInvoke(UpdateStatusHubSurface);
    }

    private void UpdateStatusHubSurface()
    {
        var connected = _statusHub.State == "Connected";
        HubStateText.Text = _statusHub.State;
        HubDetailText.Text = _statusHub.Detail;
        HubStateText.Foreground = connected ? Brushes.DarkGreen : new SolidColorBrush(Color.FromRgb(139, 86, 18));
        HubStateBorder.Background = connected
            ? new SolidColorBrush(Color.FromRgb(230, 244, 235))
            : new SolidColorBrush(Color.FromRgb(255, 241, 214));
    }

    private static string FindRepositoryRoot()
    {
        var starts = new[] { Environment.CurrentDirectory, AppContext.BaseDirectory };
        foreach (var start in starts)
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                var gitPath = Path.Combine(directory.FullName, ".git");
                if (Directory.Exists(gitPath) || File.Exists(gitPath)) return directory.FullName;
                directory = directory.Parent;
            }
        }

        return Environment.CurrentDirectory;
    }

    private void AppendLog(string message) => Dispatcher.Invoke(() =>
    {
        OperationLog.AppendText($"{DateTimeOffset.Now:HH:mm:ss}  {message}{Environment.NewLine}");
        OperationLog.ScrollToEnd();
    });

    private void ShowError(string message) => MessageBox.Show(this, message, "Operation not completed", MessageBoxButton.OK, MessageBoxImage.Warning);
    private void CancelOperation_Click(object sender, RoutedEventArgs e) => _operationCancellation?.Cancel();
    private void ShowDeploy_Click(object sender, RoutedEventArgs e) => ShowView(DeployView, "Deploy a service", "Publish a container image and create a protected ECS service behind a load balancer.");
    private void ShowActivity_Click(object sender, RoutedEventArgs e) => ShowView(ActivityView, "Activity", "Review the current deployment operation and its live output.");
    private void ShowSettings_Click(object sender, RoutedEventArgs e) => ShowView(SettingsView, "Settings", "Manage local application preferences and account presentation.");

    private void ShowView(UIElement view, string title, string subtitle)
    {
        DeployView.Visibility = Visibility.Collapsed;
        ActivityView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = Visibility.Collapsed;
        view.Visibility = Visibility.Visible;
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
    }
}
