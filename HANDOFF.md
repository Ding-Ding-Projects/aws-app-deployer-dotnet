# Handoff

## Current source state

- Public repository: Ding-Ding-Projects/aws-app-deployer-dotnet.
- Public main and the live documentation source are at 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer.
- The latest committed source is 1d7011362cff9a0a155f8864c2a5b18e19085a9f. It is local and has not been published.
- The current working tree includes a nullable-warning correction that has not been committed or rebuilt.
- The app source includes ECR image publishing, ECS Fargate and Application Load Balancer CloudFormation stack creation, target health polling, Status Hub reporting, build provenance, documentation updates, and the branded top bar.
- The top bar has a product mark, ECR to ECS Fargate to load-balancer route, live region label, and native caption controls. A local design handoff is in design/topbar-handoff.md.
- The design-board canvas is unavailable in this development session. The local reference is not a reviewed board and does not prove the built interface.
- Public documentation is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The documentation and wiki inventory remain incomplete.
- The 121-item feature inventory still has many unfinished items. No feature is waived.
- No AWS credentials were entered and no cloud resources were created.

## Build and verification state

- Build at 1d7011362cff9a0a155f8864c2a5b18e19085a9f succeeded through build.bat at 2026-11-29T14:25:02.2487714+00:00. The app build reported 1 nullable warning at StatusHubWorktrees.cs line 138.
- The built executable is src/AwsAppDeployer/bin/Release/net10.0-windows/AwsAppDeployer.exe with SHA-256 1F6005CBE531A700FB10971FAF14A0268BDD7A1522B72AA34A44B900D8B3C061. The app assembly SHA-256 is 89D2F43AC2DB7C898568D92FF31979C8CABDD7C13976921B8083BBC05584D461.
- The warning correction in the current working tree marks the worktree inspection result nullable before checking it. That change has not been rebuilt.
- The Status Hub client compiles as a separate project. The WPF compile excludes the client project's nested generated source output.
- The installer has not been built for this candidate. The earlier 0.1.0 installer baseline is not proof for this candidate.
- The Squirrel.Windows 2.0.1 packaging tool restores SharpCompress 0.17.1, which produced NuGet NU1902 warnings for GHSA-6c8g-7p36-r338, GHSA-fxh6-w476-hgr4, and GHSA-jp7f-grcv-6mjf. No mitigation is verified. The application runtime does not reference Squirrel.Windows.
- No application test suite, installer installation, live AWS deployment, or built-interface screenshots were run in this task pass.

## Remaining work

1. Scan and preserve the nullable-warning correction, then rebuild the exact new source commit.
2. Run the root installer entrypoint for the same source and version, then verify the package inventory and hashes.
3. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
4. Preserve the design-board and built-interface verification gaps. Do not claim visual acceptance from source inspection.
5. Read back the public task branch, normal release, and every downloadable release asset before claiming delivery.