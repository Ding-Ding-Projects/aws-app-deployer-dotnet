# Closeout prompt

Continue the full C# desktop deployment manager work in the public GitHub repository Ding-Ding-Projects/aws-app-deployer-dotnet.

## User goal

Build a complete tool that can publish any containerized application to Amazon ECR and deploy it to ECS on Fargate behind an Application Load Balancer. The main workspace must support the complete deployment workflow. The title bar must identify the product and its image-to-service-to-endpoint workflow.

## Current source and delivery

- Public main and the live documentation source are based on 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer. The latest committed source is 1d7011362cff9a0a155f8864c2a5b18e19085a9f; it has not been published.
- The latest build succeeded at that commit with 1 nullable warning at StatusHubWorktrees.cs line 138. The app executable was produced.
- The current working tree contains a source correction for that warning. It has not been committed or rebuilt.
- The WPF source includes a branded top bar with ECR, ECS Fargate, load-balancer route chips, the current AWS region, and native caption controls.
- The local top bar design reference is design/topbar-handoff.md. The design-board canvas was unavailable, so the reference is not a reviewed board and the built interface has not been inspected.
- The live documentation URL is https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. Documentation and wiki inventory remain incomplete.
- Most entries in the 121-item feature inventory remain unfinished. No feature is waived.
- No AWS resources have been created. ECR publication and ECS service health have not been verified.
- The Status Hub client must use explicit configuration and must not contain a private endpoint value.

## Changed paths

Directory.Packages.props, CLOSEOUT_PROMPT.md, HANDOFF.md, README.md, ROADMAP.md, build-installer.bat, build.bat, design/README.md, design/topbar-handoff.md, docs/completeness/feature-status.md, docs/deployment/load-balanced-service.md, docs/features/appearance-and-layout/capability-015.md, docs/features/completeness-and-evidence/capability-070.md, docs/features/status-reporting/capability-087.md, src/AwsAppDeployer/AwsAppDeployer.csproj, src/AwsAppDeployer/MainWindow.xaml, src/AwsAppDeployer/MainWindow.xaml.cs, src/AwsAppDeployer/Models/DeploymentResult.cs, src/AwsAppDeployer/Services/AwsSession.cs, src/AwsAppDeployer/Services/LoadBalancedStack.cs, src/AwsAppDeployer/Services/StatusHub/README.md, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.csproj, src/AwsAppDeployer/Services/StatusHub/StatusHubJson.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubPrivateEmission.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubProcess.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktreeReporter.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktrees.cs, src/AwsAppDeployer/Services/StatusHubReporter.cs, src/AwsAppDeployer/packages.lock.json, and src/AwsAppDeployer/Services/StatusHub/packages.lock.json.

## Next steps

1. Scan and preserve the nullable-warning correction, then rebuild the exact new source commit.
2. Build the installer for that same source and version, then inspect its expected outputs and hashes.
3. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
4. Do not claim visual acceptance, a release, a public image, or a healthy cloud service without the required readback.