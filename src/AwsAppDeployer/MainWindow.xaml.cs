using System.IO;
using System.Reflection;
using System.Windows;
using Amazon.SecurityToken.Model;
using AwsAppDeployer.Models;
using AwsAppDeployer.Services;
using Microsoft.Win32;

namespace AwsAppDeployer;

public partial class MainWindow : Window
{
    private readonly EcrPublisher _publisher = new(new DockerCli());
    private readonly LoadBalancedStack _stack = new();
    private CancellationTokenSource? _operationCancellation;
    private string? _verifiedImageUri;

    public MainWindow()
    {
        InitializeComponent();
        LoadProfiles();
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";
        var processPath = Environment.ProcessPath;
        var buildTime = string.IsNullOrEmpty(processPath) ? DateTimeOffset.UtcNow : File.GetLastWriteTimeUtc(processPath);
        BuildStamp.Text = $"Version {version}\nUpdated with build {buildTime.ToLocalTime():yyyy-MM-dd HH:mm zzz}";
    }

    private void LoadProfiles()
    {
        var selected = ProfileBox.Text;
        ProfileBox.ItemsSource = AwsSession.GetProfiles();
        if (!string.IsNullOrWhiteSpace(selected)) ProfileBox.Text = selected;
        else if (ProfileBox.Items.Count > 0) ProfileBox.SelectedIndex = 0;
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
            SetStatus("Account verified", true);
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
            SetStatus("Image published", true);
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
            var endpoint = await _stack.CreateAsync(GetSession(), plan, AppendLog, token);
            AppendLog($"CloudFormation completed. Service endpoint: {endpoint}");
            SetStatus("Service created", true);
            OperationState.Text = $"Service is available at {endpoint}";
            MessageBox.Show(this, $"CloudFormation reported success.\n\n{endpoint}\n\nConfirm the application itself and its health check in the target group before sharing this address.", "Stack creation completed", MessageBoxButton.OK, MessageBoxImage.Information);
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
        SetStatus("Working", false);
        AppendLog($"[{DateTimeOffset.Now:HH:mm:ss}] {label}.");
        try
        {
            await operation(_operationCancellation.Token);
            OperationState.Text = label + " completed.";
        }
        catch (OperationCanceledException)
        {
            SetStatus("Cancelled", false);
            OperationState.Text = "The local operation was cancelled. A CloudFormation stack may continue in AWS if stack creation had already started. Inspect it before retrying.";
            AppendLog("Operation cancelled. Verify AWS stack state before retrying.");
        }
        catch (Exception exception)
        {
            var message = exception.GetBaseException().Message;
            SetStatus("Needs attention", false);
            OperationState.Text = message;
            AppendLog($"Operation stopped: {message}");
            ShowError(message);
        }
        finally
        {
            _operationCancellation.Dispose();
            _operationCancellation = null;
            SetBusy(false, "Ready");
        }
    }

    private void SetBusy(bool busy, string label)
    {
        CancelButton.IsEnabled = busy;
        DeployButton.IsEnabled = !busy;
        ProfileBox.IsEnabled = !busy;
        RegionBox.IsEnabled = !busy;
        StatusPill.Text = label;
    }

    private void SetStatus(string label, bool success)
    {
        StatusPill.Text = label;
        StatusPill.Foreground = success ? System.Windows.Media.Brushes.DarkGreen : System.Windows.Media.Brushes.DarkGoldenrod;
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
