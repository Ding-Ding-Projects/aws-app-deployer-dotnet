# Handoff

## Current source state

- Public repository: Ding-Ding-Projects/aws-app-deployer-dotnet.
- Public main and the live documentation source are at 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer, based on the same commit.
- The task candidate contains the C# ECR publishing workflow, ECS Fargate and Application Load Balancer CloudFormation stack creation, health polling, Status Hub reporting, build provenance, documentation updates, and the top bar redesign.
- The top bar now has a product mark, product name, ECR to ECS Fargate to load-balancer route, live region label, and native caption controls. Its local design reference is design/topbar-handoff.md.
- The design-board canvas is unavailable in this development session. The local reference is not a reviewed board and does not prove the built interface.
- Public documentation is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The documentation and wiki inventory remain incomplete.
- The 121-item feature inventory still has many unfinished items. No feature is waived.
- No task build has yet verified the current top bar candidate. No AWS resources have been created.

## Changed paths

Directory.Packages.props, CLOSEOUT_PROMPT.md, HANDOFF.md, README.md, ROADMAP.md, build-installer.bat, build.bat, design/README.md, design/topbar-handoff.md, docs/completeness/feature-status.md, docs/deployment/load-balanced-service.md, docs/features/appearance-and-layout/capability-015.md, docs/features/completeness-and-evidence/capability-070.md, docs/features/status-reporting/capability-087.md, src/AwsAppDeployer/AwsAppDeployer.csproj, src/AwsAppDeployer/MainWindow.xaml, src/AwsAppDeployer/MainWindow.xaml.cs, src/AwsAppDeployer/Models/DeploymentResult.cs, src/AwsAppDeployer/Services/AwsSession.cs, src/AwsAppDeployer/Services/LoadBalancedStack.cs, src/AwsAppDeployer/Services/StatusHub/README.md, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.csproj, src/AwsAppDeployer/Services/StatusHub/StatusHubJson.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubPrivateEmission.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubProcess.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktreeReporter.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktrees.cs, src/AwsAppDeployer/Services/StatusHubReporter.cs, and src/AwsAppDeployer/packages.lock.json.

## Verification state

- The current task candidate has not been built after the top bar change.
- No application test suite, runtime drive, visual capture, installer installation, or AWS deployment was run in this task pass.
- The earlier 0.1.0 installer baseline is not proof for the current 0.2.0 candidate.
- The Squirrel packaging tool resolves SharpCompress 0.17.1 and has unresolved NuGet security advisories recorded in the existing dependency documentation.
- The task candidate's publication-language scan must pass before the next commit and public push.

## Next work

1. Run the root build entrypoint for the exact task commit and preserve its build log and output hash.
2. Run the root installer entrypoint for the same source and version, then verify the produced package inventory and hashes.
3. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
4. Preserve the design-board and built-interface verification gaps. Do not claim visual acceptance from source inspection.
5. Verify the public documentation source and repository homepage after any deployment.
6. Read back the public task branch, normal release, and every downloadable release asset before claiming delivery.