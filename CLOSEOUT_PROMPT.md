# Closeout prompt

Continue the full C# desktop deployment manager work in the public GitHub repository Ding-Ding-Projects/aws-app-deployer-dotnet.

## User goal

Build a complete tool that can publish any containerized application to Amazon ECR and deploy it to ECS on Fargate behind an Application Load Balancer. The main workspace must support the complete deployment workflow. The title bar must identify the product and its image-to-service-to-endpoint workflow.

## Current source and delivery

- Public main and the live documentation source are based on 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer. The latest committed source is 6b7e3f4dbe9248319e7ef2829dea379f76b9f85b; it has not been published.
- The root build succeeded at that source commit with 0 warnings and 0 errors. Static documentation was assembled.
- The generated application executable SHA-256 is E53A0FE053F2391237D2B383345974FE3DF2FBF5D7007285F78308FDB36D79D1. The application assembly SHA-256 is 08E30E0EE8DCF931CCE2C9CFE757713040531C889E50DCAAF89CE19A7F9F8E9D.
- Installer packaging created the 0.2.0 NuGet package, SHA-256 33EC435F674A51FB81870D4579129353169B69543F022032279EDD13B0472E2A, but Squirrel.Windows did not produce Setup.exe or RELEASES.
- The current working tree contains a correction in scripts/package-squirrel.ps1. It quotes the package and release paths in ProcessStartInfo.Arguments, waits for Squirrel.Windows, and reads the process exit code directly. This fix has not been rebuilt.
- Packaging restore reported SharpCompress security advisories and a DeltaCompressionDotNet compatibility warning. No mitigation has been verified.
- The WPF source includes a branded top bar with ECR, ECS Fargate, load-balancer route chips, the current AWS region, and native caption controls.
- The local top bar design reference is design/topbar-handoff.md. The design-board canvas was unavailable, so the reference is not a reviewed board and the built interface has not been inspected.
- The live documentation URL is https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. Documentation and wiki inventory remain incomplete.
- Most entries in the 121-item feature inventory remain unfinished. No feature is waived.
- No AWS resources have been created. ECR publication and ECS service health have not been verified.
- The Status Hub client must use explicit configuration and must not contain a private endpoint value.

## Changed paths

Directory.Packages.props, CLOSEOUT_PROMPT.md, HANDOFF.md, README.md, ROADMAP.md, build-installer.bat, build.bat, design/README.md, design/topbar-handoff.md, docs/completeness/feature-status.md, docs/deployment/load-balanced-service.md, docs/features/appearance-and-layout/capability-015.md, docs/features/build-and-installation/capability-091.md, docs/features/build-and-installation/capability-096.md, docs/features/completeness-and-evidence/capability-070.md, docs/features/status-reporting/capability-087.md, scripts/package-squirrel.ps1, src/AwsAppDeployer/AwsAppDeployer.csproj, src/AwsAppDeployer/MainWindow.xaml, src/AwsAppDeployer/MainWindow.xaml.cs, src/AwsAppDeployer/Models/DeploymentResult.cs, src/AwsAppDeployer/Services/AwsSession.cs, src/AwsAppDeployer/Services/LoadBalancedStack.cs, src/AwsAppDeployer/Services/StatusHub/README.md, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.csproj, src/AwsAppDeployer/Services/StatusHub/StatusHubJson.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubPrivateEmission.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubProcess.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktreeReporter.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktrees.cs, src/AwsAppDeployer/Services/StatusHubReporter.cs, src/AwsAppDeployer/packages.lock.json, and src/AwsAppDeployer/Services/StatusHub/packages.lock.json.

## Next steps

1. Scan and preserve the packaging-script correction, then rerun build-installer.bat against the exact source commit.
2. Verify Setup.exe, RELEASES, package inventory, source provenance, and hashes.
3. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
4. Do not claim visual acceptance, a release, a public image, or a healthy cloud service without the required readback.