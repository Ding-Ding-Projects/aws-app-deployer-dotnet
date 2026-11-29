# Handoff

## Current source state

- Public repository: Ding-Ding-Projects/aws-app-deployer-dotnet.
- Public main and the live documentation source are at 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer.
- The latest committed source is 8fb450b1760bb20d7a40e5ea53d64508817d964f. It is local and has not been published.
- The current working tree includes a nullable-warning correction that has not been committed or rebuilt.
- The app source includes ECR image publishing, ECS Fargate and Application Load Balancer CloudFormation stack creation, target health polling, Status Hub reporting, build provenance, documentation updates, and the branded top bar.
- The top bar has a product mark, ECR to ECS Fargate to load-balancer route, live region label, and native caption controls. A local design handoff is in design/topbar-handoff.md.
- The design-board canvas is unavailable in this development session. The local reference is not a reviewed board and does not prove the built interface.
- Public documentation is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The documentation and wiki inventory remain incomplete.
- The 121-item feature inventory still has many unfinished items. No feature is waived.
- No AWS credentials were entered and no cloud resources were created.

## Build and verification state

- Build through build.bat succeeded at commit 8fb450b1760bb20d7a40e5ea53d64508817d964f on 2026-11-29T14:31:51.7347161+00:00 with 0 warnings and 0 errors. The static documentation was assembled.
- The generated executable is src/AwsAppDeployer/bin/Release/net10.0-windows/AwsAppDeployer.exe, 162304 bytes, SHA-256 E53A0FE053F2391237D2B383345974FE3DF2FBF5D7007285F78308FDB36D79D1. The app assembly is 121344 bytes, SHA-256 480D295DFB7C5F0015F888FF7CB90095CA29654E799852D332A5FA7B0F0C4CBA.
- The separate Status Hub client project builds, and the WPF compile excludes nested client build outputs.
- The installer has not been built for this candidate. The earlier 0.1.0 installer baseline is not proof for this candidate.
- The Squirrel.Windows 2.0.1 packaging tool restores SharpCompress 0.17.1, which produced NuGet NU1902 warnings for GHSA-6c8g-7p36-r338, GHSA-fxh6-w476-hgr4, and GHSA-jp7f-grcv-6mjf. No mitigation is verified. The application runtime does not reference Squirrel.Windows.
- No application test suite, installer installation, live AWS deployment, or built-interface screenshots were run in this task pass.

## Remaining work

1. Build the installer from the final source commit and verify its package inventory and hashes.
2. Complete the applicable feature inventory, documentation, wiki, and deployment requirements without claiming unfinished work.
3. Preserve the design-board and built-interface verification gaps. Do not claim visual acceptance from source inspection.
4. Read back the public task branch, normal release, and every downloadable release asset before claiming delivery.