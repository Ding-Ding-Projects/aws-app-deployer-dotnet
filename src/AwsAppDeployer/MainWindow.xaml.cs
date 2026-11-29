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
    private readonly ManagedDeploymentManager _deploymentManager = new();
    private readonly DeploymentCatalog _deploymentCatalog = new();
    private readonly StatusHubReporter _statusHub;
    private CancellationTokenSource? _operationCancellation;
    private string? _verifiedImageUri;
    private string? _verifiedImageProfileName;
    private string? _verifiedImageRegion;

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
            var session = GetSession();
            var image = await _publisher.PublishAsync(session, RepositoryBox.Text, ImageTagBox.Text,
                BuildContextBox.Text, SourceImageBox.Text, AppendLog, token);
            _verifiedImageUri = image;
            _verifiedImageProfileName = session.ProfileName;
            _verifiedImageRegion = session.RegionName;
            ImageUriBox.Text = image;
            await RefreshDeploymentCatalogAsync(token);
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
        if (!string.Equals(ProfileBox.Text.Trim(), _verifiedImageProfileName, StringComparison.Ordinal) ||
            !string.Equals(RegionBox.Text.Trim(), _verifiedImageRegion, StringComparison.Ordinal))
        {
            ShowError("The selected profile and region differ from the image publication context. Verify access and publish the image again for the deployment account and region.");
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
        var message = $"A new CloudFormation stack will create an internet-facing load balancer and {plan.DesiredTaskCount} Fargate task(s) in private subnets. It also creates an ECS cluster, execution role, security groups, target group, listener, task definition, and log group. Stack termination protection will be enabled.\n\n{protocolNote}\n\nAWS charges may apply for the load balancer, each running task, logs, and network egress. Private subnet routes must provide NAT or ECR VPC endpoint access. No existing stack will be updated or deleted.\n\nCreate stack '{plan.StackName}' in {RegionBox.Text.Trim()}?";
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
                    result.VerifiedAtUtc,
                    result.DesiredTaskCount), token);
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
        if (!int.TryParse(DesiredTaskCountBox.Text, out var desiredTaskCount)) throw new InvalidOperationException("Enter a whole-number Fargate task count between 1 and 10.");
        return new DeploymentPlan($"{projectName}-service", projectName, imageUri, port, desiredTaskCount,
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
        ActivityView.IsEnabled = !busy;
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
            CatalogState.Text = deployments.Count == 0
                ? "No locally recorded deployments yet. A deployment appears here only after the application health check succeeds."
                : "Checking the exact saved stack, ECS service, target group, and current service state before enabling actions.";
            var cards = new List<ManagedDeploymentCard>(deployments.Count);
            foreach (var deployment in deployments)
            {
                cancellationToken.ThrowIfCancellationRequested();
                AwsSession? session = null;
                try
                {
                    session = AwsSession.Open(deployment.ProfileName, deployment.Region);
                    var inspection = await _deploymentManager.InspectAsync(
                        session,
                        deployment,
                        cancellationToken);
                    var hasNewImage = !string.IsNullOrWhiteSpace(_verifiedImageUri) &&
                                      !string.Equals(_verifiedImageUri, deployment.ImageUri, StringComparison.Ordinal) &&
                                      string.Equals(_verifiedImageProfileName, deployment.ProfileName, StringComparison.Ordinal) &&
                                      string.Equals(_verifiedImageRegion, deployment.Region, StringComparison.Ordinal);
                    cards.Add(ManagedDeploymentManager.ToCard(inspection, hasNewImage));
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    var deletionConfirmed = false;
                    if (session is not null)
                    {
                        try
                        {
                            deletionConfirmed = await _deploymentManager.IsStackDeletionConfirmedAsync(session, deployment, cancellationToken);
                        }
                        catch
                        {
                            deletionConfirmed = false;
                        }
                    }

                    cards.Add(deletionConfirmed
                        ? new ManagedDeploymentCard(
                            deployment,
                            "Stack deletion confirmed",
                            "The exact saved CloudFormation stack is absent or deleted. Only the local catalog entry remains.",
                            false, false, false, false, false, false, true, true)
                        : new ManagedDeploymentCard(
                            deployment,
                            "Actions unavailable",
                            $"Ownership or live state could not be verified: {exception.GetBaseException().Message}",
                            false, false, false, false, false, false, false, false));
                }
            }

            DeploymentList.ItemsSource = cards;
            CatalogState.Text = deployments.Count == 0
                ? "No locally recorded deployments yet. A deployment appears here only after the application health check succeeds."
                : $"{deployments.Count} local record(s). Actions are enabled only when current stack, service, target-group, and application state match the saved identifiers.";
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
            var inspection = await _deploymentManager.InspectAsync(
                AwsSession.Open(deployment.ProfileName, deployment.Region),
                deployment,
                token);
            if (inspection.CurrentDesiredTaskCount <= 0 || inspection.RunningTaskCount < inspection.CurrentDesiredTaskCount ||
                inspection.PendingTaskCount != 0 || inspection.HealthyTargetCount < inspection.CurrentDesiredTaskCount ||
                inspection.ApplicationHealthStatusCode is not (>= 200 and <= 399))
                throw new InvalidOperationException("The recorded service did not pass the current task, target-group, and endpoint checks. The previous successful catalog record was preserved.");
            await SaveInspectionAsync(deployment, inspection, true, cancellationToken: token);
            await RefreshDeploymentCatalogAsync(token);
            AppendLog($"Live service health verified: {inspection.RunningTaskCount}/{inspection.CurrentDesiredTaskCount} tasks running, {inspection.HealthyTargetCount} healthy targets, HTTP {inspection.ApplicationHealthStatusCode}.");
            OperationState.Text = $"Live health verified at {inspection.CheckedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss zzz}.";
            SetStatus("Service healthy", true);
            QueueStatusHubUpdate("Live service health check completed.", "Service healthy");
        });
    }

    private async Task SaveInspectionAsync(
        ManagedDeployment deployment,
        ManagedDeploymentInspection inspection,
        bool healthVerified,
        string? imageUri = null,
        CancellationToken cancellationToken = default)
    {
        var resumeCount = inspection.CurrentDesiredTaskCount > 0
            ? inspection.CurrentDesiredTaskCount
            : Math.Max(deployment.ResumeTaskCount, Math.Max(deployment.DesiredTaskCount, 1));
        await _deploymentCatalog.SaveAsync(deployment with
        {
            ImageUri = imageUri ?? deployment.ImageUri,
            DesiredTaskCount = inspection.CurrentDesiredTaskCount,
            ResumeTaskCount = resumeCount,
            RunningTaskCount = inspection.RunningTaskCount,
            HealthyTargetCount = inspection.HealthyTargetCount,
            ApplicationHealthStatusCode = healthVerified ? inspection.ApplicationHealthStatusCode ?? 0 : 0,
            VerifiedAtUtc = healthVerified ? inspection.CheckedAtUtc : deployment.VerifiedAtUtc
        }, cancellationToken);
    }

    private static ManagedDeployment? GetDeployment(object sender) =>
        (sender as FrameworkElement)?.Tag as ManagedDeployment;

    private static bool ConfirmAction(string prompt, string title) =>
        MessageBox.Show(prompt, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    private async Task<ManagedDeploymentInspection?> ReadCurrentStateBeforeOfferAsync(ManagedDeployment deployment)
    {
        if (_operationCancellation is not null) return null;
        try
        {
            return await _deploymentManager.InspectAsync(
                AwsSession.Open(deployment.ProfileName, deployment.Region),
                deployment,
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            ShowError($"Ownership or current service state could not be verified, so no action is available: {exception.GetBaseException().Message}");
            await RefreshDeploymentCatalogAsync();
            return null;
        }
    }

    private async void StartDeployment_Click(object sender, RoutedEventArgs e)
    {
        var deployment = GetDeployment(sender);
        if (deployment is null) return;
        var live = await ReadCurrentStateBeforeOfferAsync(deployment);
        if (live is null) return;
        var card = ManagedDeploymentManager.ToCard(live, hasNewImage: false);
        if (!card.CanStart)
        {
            ShowError("The latest verified state does not allow starting this deployment.");
            await RefreshDeploymentCatalogAsync();
            return;
        }
        if (!ConfirmAction($"Start '{deployment.DisplayName}' with {deployment.ResumeTaskCount} Fargate task(s)? Running tasks add compute and network charges.", "Confirm service start")) return;
        await RunDeploymentLifecycleAsync(deployment, "Starting service", async (session, token) =>
        {
            var state = await _deploymentManager.StartAsync(session, deployment, AppendLog, token);
            await SaveInspectionAsync(deployment, state, true, cancellationToken: token);
            return state;
        });
    }

    private async void StopDeployment_Click(object sender, RoutedEventArgs e)
    {
        var deployment = GetDeployment(sender);
        if (deployment is null) return;
        var live = await ReadCurrentStateBeforeOfferAsync(deployment);
        if (live is null) return;
        if (!ManagedDeploymentManager.ToCard(live, hasNewImage: false).CanStop)
        {
            ShowError("The latest verified state does not allow stopping this deployment.");
            await RefreshDeploymentCatalogAsync();
            return;
        }
        if (!ConfirmAction($"Stop '{deployment.DisplayName}' by scaling its catalog-owned ECS service to zero tasks? Its CloudFormation stack and ECR image remain.", "Confirm service stop")) return;
        await RunDeploymentLifecycleAsync(deployment, "Stopping service", async (session, token) =>
        {
            var state = await _deploymentManager.StopAsync(session, deployment, AppendLog, token);
            await SaveInspectionAsync(deployment, state, false, cancellationToken: token);
            return state;
        });
    }

    private async void RestartDeployment_Click(object sender, RoutedEventArgs e)
    {
        var deployment = GetDeployment(sender);
        if (deployment is null) return;
        var live = await ReadCurrentStateBeforeOfferAsync(deployment);
        if (live is null) return;
        if (!ManagedDeploymentManager.ToCard(live, hasNewImage: false).CanRestart)
        {
            ShowError("The latest verified state does not allow restarting this deployment.");
            await RefreshDeploymentCatalogAsync();
            return;
        }
        if (!ConfirmAction($"Restart '{deployment.DisplayName}'? The recorded service will scale to zero, then return to {deployment.ResumeTaskCount} task(s). Compute and network charges continue after it starts.", "Confirm service restart")) return;
        await RunDeploymentLifecycleAsync(deployment, "Restarting service", async (session, token) =>
        {
            var state = await _deploymentManager.RestartAsync(session, deployment, AppendLog, token);
            await SaveInspectionAsync(deployment, state, true, cancellationToken: token);
            return state;
        });
    }

    private async void UpdateDeployment_Click(object sender, RoutedEventArgs e)
    {
        var deployment = GetDeployment(sender);
        if (deployment is null) return;
        if (string.IsNullOrWhiteSpace(_verifiedImageUri) || string.Equals(_verifiedImageUri, deployment.ImageUri, StringComparison.Ordinal))
        {
            ShowError("Publish a different image to ECR before updating this deployment.");
            return;
        }
        if (!string.Equals(_verifiedImageProfileName, deployment.ProfileName, StringComparison.Ordinal) ||
            !string.Equals(_verifiedImageRegion, deployment.Region, StringComparison.Ordinal))
        {
            ShowError("The newly published image was not verified in this deployment's saved profile and region.");
            return;
        }
        var live = await ReadCurrentStateBeforeOfferAsync(deployment);
        if (live is null) return;
        var hasNewImage = !string.Equals(_verifiedImageUri, deployment.ImageUri, StringComparison.Ordinal);
        if (!ManagedDeploymentManager.ToCard(live, hasNewImage).CanUpdate)
        {
            ShowError("The latest verified state does not allow updating this deployment.");
            await RefreshDeploymentCatalogAsync();
            return;
        }
        if (!ConfirmAction($"Update '{deployment.DisplayName}' from image {deployment.ImageUri} to {_verifiedImageUri}? CloudFormation will update only the validated catalog-owned stack. Existing task count and network settings are retained.", "Confirm image update")) return;
        var newImage = _verifiedImageUri;
        await RunDeploymentLifecycleAsync(deployment, "Updating service image", async (session, token) =>
        {
            var state = await _deploymentManager.UpdateImageAsync(session, deployment, newImage, AppendLog, token);
            await SaveInspectionAsync(deployment, state, true, newImage, token);
            return state;
        });
    }

    private async void DuplicateDeployment_Click(object sender, RoutedEventArgs e)
    {
        var deployment = GetDeployment(sender);
        if (deployment is null) return;
        await RunOperationAsync($"Preparing duplicate of {deployment.DisplayName}", async token =>
        {
            var inspection = await _deploymentManager.InspectAsync(AwsSession.Open(deployment.ProfileName, deployment.Region), deployment, token);
            if (!ManagedDeploymentManager.ToCard(inspection, hasNewImage: false).CanDuplicate)
                throw new InvalidOperationException("The latest verified state does not allow duplicating this deployment.");
            var catalog = await _deploymentCatalog.LoadAsync(token);
            var newName = ChooseDuplicateProjectName(deployment.ProjectName, catalog);
            ProfileBox.Text = deployment.ProfileName;
            RegionBox.Text = deployment.Region;
            ProjectNameBox.Text = newName;
            VpcBox.Text = deployment.VpcId;
            ContainerPortBox.Text = deployment.ContainerPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            DesiredTaskCountBox.Text = Math.Max(deployment.ResumeTaskCount, deployment.DesiredTaskCount).ToString(System.Globalization.CultureInfo.InvariantCulture);
            HealthPathBox.Text = deployment.HealthCheckPath;
            PublicSubnetsBox.Text = string.Join(Environment.NewLine, deployment.PublicSubnetIds);
            PrivateSubnetsBox.Text = string.Join(Environment.NewLine, deployment.PrivateSubnetIds);
            CertificateBox.Text = deployment.TlsCertificateArn;
            _verifiedImageUri = deployment.ImageUri;
            _verifiedImageProfileName = deployment.ProfileName;
            _verifiedImageRegion = deployment.Region;
            ImageUriBox.Text = deployment.ImageUri;
            ShowView(DeployView, "Duplicate as a new service", "Review the copied configuration, then confirm creation of a separate CloudFormation stack.");
            OperationState.Text = "Duplicate prepared. No AWS resources have been created; use Review deployment to inspect costs and confirm the new stack.";
            AppendLog($"Prepared '{newName}' from the validated catalog entry. Existing resources were not changed.");
        });
    }

    private static string ChooseDuplicateProjectName(string sourceName, IReadOnlyList<ManagedDeployment> deployments)
    {
        var names = deployments.Select(item => item.ProjectName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var index = 1; index <= 999; index++)
        {
            var suffix = index == 1 ? "-copy" : $"-copy{index}";
            var prefixLength = Math.Max(1, 24 - suffix.Length);
            var prefix = sourceName[..Math.Min(sourceName.Length, prefixLength)].TrimEnd('-');
            if (string.IsNullOrWhiteSpace(prefix)) prefix = "service";
            var candidate = prefix + suffix;
            if (!names.Contains(candidate)) return candidate;
        }

        throw new InvalidOperationException("No unused duplicate name could be generated from the local catalog. No AWS resources were changed.");
    }

    private async void RetrieveDeploymentLogs_Click(object sender, RoutedEventArgs e)
    {
        var deployment = GetDeployment(sender);
        if (deployment is null) return;
        await RunOperationAsync($"Retrieving recent logs for {deployment.DisplayName}", async token =>
        {
            var lines = await _deploymentManager.RetrieveRecentLogsAsync(AwsSession.Open(deployment.ProfileName, deployment.Region), deployment, token);
            RetrievedLogs.Text = lines.Count == 0 ? "No log events were returned for the previous hour." : string.Join(Environment.NewLine, lines);
            RetrievedLogs.ScrollToEnd();
            await RefreshDeploymentCatalogAsync(token);
            AppendLog($"Retrieved {lines.Count} recent log lines from the validated deployment log group. Log contents were not written to the operation log or catalog.");
        });
    }

    private async void RemoveDeployment_Click(object sender, RoutedEventArgs e)
    {
        var card = (sender as FrameworkElement)?.Tag as ManagedDeploymentCard;
        var deployment = card?.Deployment ?? GetDeployment(sender);
        if (deployment is null) return;

        AwsSession session;
        try
        {
            session = AwsSession.Open(deployment.ProfileName, deployment.Region);
        }
        catch (Exception exception)
        {
            ShowError($"The recorded profile could not be opened. The deployment and catalog entry were left unchanged: {exception.GetBaseException().Message}");
            return;
        }
        if (card?.StackDeletionConfirmed == true)
        {
            await RemoveStaleCatalogRecordAsync(session, deployment);
            return;
        }

        ManagedDeploymentInspection live;
        try
        {
            live = await _deploymentManager.InspectAsync(session, deployment, CancellationToken.None);
        }
        catch (Exception exception)
        {
            try
            {
                if (await _deploymentManager.IsStackDeletionConfirmedAsync(session, deployment, CancellationToken.None))
                {
                    await RemoveStaleCatalogRecordAsync(session, deployment);
                    return;
                }
            }
            catch (Exception deletionCheckException)
            {
                ShowError($"Ownership and deletion state could not be verified. The catalog entry was preserved. {deletionCheckException.GetBaseException().Message}");
                await RefreshDeploymentCatalogAsync();
                return;
            }

            ShowError($"Ownership or live service state could not be verified. Removal is unavailable: {exception.GetBaseException().Message}");
            await RefreshDeploymentCatalogAsync();
            return;
        }

        if (!ManagedDeploymentManager.ToCard(live, hasNewImage: false).CanRemove)
        {
            ShowError("The validated stack is not in a stable state and cannot be removed now.");
            await RefreshDeploymentCatalogAsync();
            return;
        }

        var prompt = $"Permanently remove deployment '{deployment.DisplayName}' from stack '{deployment.StackName}'?\n\nThis deletes the validated CloudFormation stack and its ECS service, running tasks, cluster, task definition, load balancer, listener, target group, security groups, execution role, and CloudWatch log group and logs. The local catalog entry is removed only after stack deletion is confirmed. The ECR repository and published image are retained. This action cannot be undone.";
        if (!ConfirmAction(prompt, "Confirm deployment removal")) return;

        await RunOperationAsync($"Removing {deployment.DisplayName}", async token =>
        {
            var session = AwsSession.Open(deployment.ProfileName, deployment.Region);
            await _deploymentManager.DeleteOwnedStackAsync(session, deployment, AppendLog, token);
            try
            {
                await _deploymentCatalog.RemoveAsync(deployment.Id, token);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                AppendLog($"Stack deletion was confirmed, but the local catalog record could not be removed: {exception.Message}");
                CatalogState.Text = "The AWS stack was deleted, but its local record remains because the catalog write failed.";
                return;
            }

            RetrievedLogs.Clear();
            await RefreshDeploymentCatalogAsync(token);
            SetStatus("Deployment removed", true);
            OperationState.Text = $"The confirmed stack '{deployment.StackName}' was deleted and its local catalog entry removed. The ECR repository and image were retained.";
            QueueStatusHubUpdate("A catalog-owned deployment stack was removed after explicit confirmation.", "Deployment removed");
        });
    }

    private async Task RemoveStaleCatalogRecordAsync(AwsSession session, ManagedDeployment deployment)
    {
        if (!ConfirmAction(
                $"The exact stack '{deployment.StackName}' for '{deployment.DisplayName}' is already absent or marked DELETE_COMPLETE. Remove only this local catalog record? No AWS resources will be changed.",
                "Confirm stale catalog record removal")) return;

        await RunOperationAsync($"Removing stale catalog record for {deployment.DisplayName}", async token =>
        {
            if (!await _deploymentManager.IsStackDeletionConfirmedAsync(session, deployment, token))
                throw new InvalidOperationException("The exact stack is present again. The local catalog record was preserved.");
            await _deploymentCatalog.RemoveAsync(deployment.Id, token);
            await RefreshDeploymentCatalogAsync(token);
            RetrievedLogs.Clear();
            SetStatus("Catalog record removed", true);
            OperationState.Text = $"Removed only the local record for the already deleted stack '{deployment.StackName}'. No AWS resources were changed.";
        });
    }

    private async Task RunDeploymentLifecycleAsync(
        ManagedDeployment deployment,
        string label,
        Func<AwsSession, CancellationToken, Task<ManagedDeploymentInspection>> operation)
    {
        await RunOperationAsync(label, async token =>
        {
            var inspection = await operation(AwsSession.Open(deployment.ProfileName, deployment.Region), token);
            await RefreshDeploymentCatalogAsync(token);
            var summary = $"{inspection.RunningTaskCount}/{inspection.CurrentDesiredTaskCount} tasks running, {inspection.HealthyTargetCount} healthy targets";
            OperationState.Text = $"{deployment.DisplayName}: {summary}.";
            AppendLog($"{label} completed and the current recorded service state was rechecked: {summary}.");
            SetStatus(label, true);
            QueueStatusHubUpdate($"{label} completed for a verified catalog-owned service.", label);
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
