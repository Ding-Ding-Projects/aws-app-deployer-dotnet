# Closeout prompt

Continue the full C# desktop deployment manager work in the public GitHub repository Ding-Ding-Projects/aws-app-deployer-dotnet.

## User goal

Build a complete tool that can publish any containerized application to Amazon ECR and deploy it to ECS on Fargate behind an Application Load Balancer. The main workspace must support the complete deployment workflow. The title bar must identify the product and its image-to-service-to-endpoint workflow.

## Current source and delivery

- Public main and the live documentation source are based on 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer. The latest committed source is 0f07b1d485040ff74ac517942d2b1ee95cd518e7; it has not been published.
- The current working tree contains the nested build-output exclusion required to keep the referenced Status Hub client metadata out of the WPF compile.
- Build attempt 0f07b1d485040ff74ac517942d2b1ee95cd518e7 compiled the separate Status Hub client but then stopped with 4 compiler errors and 12 nullable warnings. Commit b8797300213e2e8e894453d9a5f8e0b8c6d00c2d added fixes. The latest build then stopped with 8 duplicate assembly-attribute errors and no warnings; the current exclusion fix has not been rebuilt.
- The WPF source includes a branded top bar with ECR, ECS Fargate, load-balancer route chips, the current AWS region, and native caption controls.
- The local top bar design reference is design/topbar-handoff.md. The design-board canvas was unavailable, so the reference is not a reviewed board and the built interface has not been inspected.
- The live documentation URL is https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. Documentation and wiki inventory remain incomplete.
- Most entries in the 121-item feature inventory remain unfinished. No feature is waived.
- No AWS resources have been created. ECR publication and ECS service health have not been verified.
- The Status Hub client must use explicit configuration and must not contain a private endpoint value.

## Changed paths

Directory.Packages.props, CLOSEOUT_PROMPT.md, HANDOFF.md, README.md, ROADMAP.md, build-installer.bat, build.bat, design/README.md, design/topbar-handoff.md, docs/completeness/feature-status.md, docs/deployment/load-balanced-service.md, docs/features/appearance-and-layout/capability-015.md, docs/features/completeness-and-evidence/capability-070.md, docs/features/status-reporting/capability-087.md, src/AwsAppDeployer/AwsAppDeployer.csproj, src/AwsAppDeployer/MainWindow.xaml, src/AwsAppDeployer/MainWindow.xaml.cs, src/AwsAppDeployer/Models/DeploymentResult.cs, src/AwsAppDeployer/Services/AwsSession.cs, src/AwsAppDeployer/Services/LoadBalancedStack.cs, src/AwsAppDeployer/Services/StatusHub/README.md, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.csproj, src/AwsAppDeployer/Services/StatusHub/StatusHubJson.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubPrivateEmission.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubProcess.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktreeReporter.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktrees.cs, src/AwsAppDeployer/Services/StatusHubReporter.cs, src/AwsAppDeployer/packages.lock.json, and src/AwsAppDeployer/Services/StatusHub/packages.lock.json.

## Next steps

1. Scan and preserve the nested build-output exclusion, then create a source commit.
2. Run the root build entrypoint against that exact commit, then build the installer against the same source and version.
3. Preserve the exact source commit and output hashes for both build results.
4. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
5. Do not claim visual acceptance, a release, a public image, or a healthy cloud service without the required readback.