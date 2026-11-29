# Closeout prompt

Continue the full C# desktop deployment manager work in the public GitHub repository Ding-Ding-Projects/aws-app-deployer-dotnet.

## User goal

Build a complete tool that can publish any containerized application to Amazon ECR and deploy it to ECS on Fargate behind an Application Load Balancer. The main workspace must support the complete deployment workflow. The title bar must identify the product and its image-to-service-to-endpoint workflow.

## Current source and delivery

- Public main and the live documentation source are based on 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer. The latest committed source is ab53451680f377f0568505f54eb22784be422522; it is pushed to the task branch but not integrated into main.
- At f5dba470daea596f3efffba43e97d97e6dc6b341 the application compile succeeded with 0 warnings and 0 errors, then the PDF step stopped because docs/api/README.md had no generated page. build-installer.bat exited 1 before installer packaging.
- At ab53451680f377f0568505f54eb22784be422522 application compilation and site composition succeeded, but PDF generation stopped when the invoked PowerShell host could not resolve Get-FileHash. build-installer.bat exited 1 before PDF or installer outputs.
- The previous successful source b5816f19b2c5bfef25020dfefb3400bcfd989c26 produced version 0.2.0 Setup.exe, RELEASES, and the full nupkg. Its hashes are in HANDOFF.md.
- The current working tree contains a .NET SHA-256 helper, the API-category composer fix, locked restore changes, the Squirrel tools lockfile, and updated failure documentation. These changes have not been built together.
- Packaging restore reported SharpCompress security advisories and a DeltaCompressionDotNet compatibility warning. No mitigation has been verified.
- The WPF source includes a branded top bar with ECR, ECS Fargate, load-balancer route chips, the current AWS region, and native caption controls.
- The local top bar design reference is design/topbar-handoff.md. The design-board canvas was unavailable, so the reference is not a reviewed board and the built interface has not been inspected.
- GitHub Pages is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field matches. Complete article and wiki content is not verified, and the GitHub Wiki has no first page.
- Most entries in the 121-item feature inventory remain unfinished. No feature is waived.
- No AWS resources have been created. ECR publication and ECS service health have not been verified.

## Changed paths

Directory.Packages.props, .gitignore, CLOSEOUT_PROMPT.md, HANDOFF.md, README.md, ROADMAP.md, build-installer.bat, build.bat, download-dependencies.bat, design/README.md, design/topbar-handoff.md, docs/completeness/feature-status.md, docs/deployment/load-balanced-service.md, docs/features/appearance-and-layout/capability-015.md, docs/features/build-and-installation/capability-091.md, docs/features/build-and-installation/capability-096.md, docs/features/completeness-and-evidence/capability-070.md, docs/features/repository-records/capability-116.md, docs/features/status-reporting/capability-087.md, packaging/Squirrel.Tools.csproj, packaging/Squirrel.Tools.packages.lock.json, scripts/build-docs-pdf.ps1, scripts/compose-site.ps1, scripts/package-squirrel.ps1, src/AwsAppDeployer/AwsAppDeployer.csproj, src/AwsAppDeployer/MainWindow.xaml, src/AwsAppDeployer/MainWindow.xaml.cs, src/AwsAppDeployer/Models/DeploymentResult.cs, src/AwsAppDeployer/Services/AwsSession.cs, src/AwsAppDeployer/Services/LoadBalancedStack.cs, src/AwsAppDeployer/Services/StatusHub/README.md, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubClient.csproj, src/AwsAppDeployer/Services/StatusHub/StatusHubJson.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubPrivateEmission.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubProcess.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktreeReporter.cs, src/AwsAppDeployer/Services/StatusHub/StatusHubWorktrees.cs, src/AwsAppDeployer/Services/StatusHubReporter.cs, src/AwsAppDeployer/packages.lock.json, and src/AwsAppDeployer/Services/StatusHub/packages.lock.json.

## Next steps

1. Export and scan the updated public documentation, then preserve the hash helper, API-category composer, and locked restore changes.
2. Rebuild the website and installer from the exact new source commit, then verify the PDF inventory, links, page size, and all output hashes.
3. Integrate the completed task into public main, verify the live documentation and homepage, then publish the normal release assets.
4. Keep unbuilt and unverified feature requirements visible. Do not claim visual acceptance, live AWS health, or installer operation without evidence.
