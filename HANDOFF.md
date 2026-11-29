# Handoff

## Current source state

- Public repository: `Ding-Ding-Projects/aws-app-deployer-dotnet`.
- Default branch: `main`. No source commit or public source push exists yet.
- The WPF project builds through root `build.bat` with .NET SDK 10.0.301. The last build returned 0 warnings and 0 errors.
- ECR source includes profile-based AWS identity verification, repository creation with immutable tags and scan-on-push, Docker login via standard input, local Dockerfile builds or image pull/tag, and ECR push.
- The CloudFormation source creates a protected ECS/Fargate service in private subnets behind a public Application Load Balancer. It requires separate public and private subnets, uses task security-group ingress from the load balancer, and supports an optional ACM certificate.
- No AWS credentials were entered and no cloud resources were created. Live service health and load-balancer routing are unverified.

## Security and verification

- The app dependency restore is clean after moving Squirrel.Windows out of the runtime project.
- `build-installer.bat 0.1.0` produced `Setup.exe`, `RELEASES`, and `AwsAppDeployer-0.1.0-full.nupkg`. Installation, launch, update, and uninstall behavior remain unverified.
- The optional Squirrel.Windows 2.0.1 packaging tool restores SharpCompress 0.17.1, which produced NuGet NU1902 warnings for GHSA-6c8g-7p36-r338, GHSA-fxh6-w476-hgr4, and GHSA-jp7f-grcv-6mjf. No mitigation is verified. The app runtime does not reference Squirrel.Windows.
- The first app build failed on source compilation errors. Those were repaired; the latest build completed with 0 warnings and 0 errors.
- No application test suite has been run. No built-interface screenshots or runtime AWS acceptance exists.
- The public-language scan currently sees zero tracked files because the first source commit has not been created. Scan the complete staged tree before the first commit and before each push.

## Remaining work

The full product feature inventory is not implemented. The complete status list is in `docs/completeness/feature-status.md`; public docs hosting, the GitHub wiki, design-board review, installer security, actual AWS deployment, release workflows, and most application settings and tools remain incomplete.
