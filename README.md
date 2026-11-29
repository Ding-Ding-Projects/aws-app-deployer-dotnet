# AWS App Deployer

AWS App Deployer is a C# Windows desktop tool for copying container images into Amazon ECR and creating an Amazon ECS Fargate service behind an Application Load Balancer.

**Development status:** Root build and installer packaging succeeded at source `801f538ff2fdf397c1f80bb5d2d869659e75c2b9`. Its 212-page phone-size PDF is 270 x 480 points, has 150 named destinations, 298 internal links, and 123 external links, and is 1,449,802 bytes with SHA-256 `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`. Page 16 still clips the final character of the `REQ-005` title. The current unbuilt source adds the PDF wrapping correction, configurable task count, catalog-owned lifecycle actions, and CloudWatch Logs support. No AWS resources have been created. The 121-item feature coverage record still contains many incomplete requirements.

## Quick start

1. Install Docker Desktop and sign in to AWS with a named profile. For IAM Identity Center, sign in with `aws sso login --profile <profile>`.
2. Run `build.bat` to compile the desktop project.
3. Start the application from `src/AwsAppDeployer/bin/Release/net10.0-windows/AwsAppDeployer.exe`.
4. Verify the AWS profile and region, then build from a local `Dockerfile` or enter an image reference that Docker can pull.
5. Publish the image to a private ECR repository.
6. Enter one VPC, at least two public load-balancer subnets, at least two separate private task subnets, the container port, the health-check path, and a desired count from 1 to 10 tasks.
7. Review the billable resources and confirm stack creation. Use an ACM certificate to enable HTTPS and redirect HTTP to HTTPS.

Successful service health checks are recorded in a local catalog under Activity. The catalog is limited to deployments created by this application; it does not discover or adopt resources. Use **Check live health** to refresh a saved entry through its selected profile, ECS service, target group, and endpoint. See the [managed deployment guide](docs/deployment/managed-deployments.md).

New deployments create dedicated CloudFormation stacks; existing stacks are never discovered or adopted. Activity enables start, stop, restart, image update, duplicate-as-new, recent log retrieval, and removal only after the exact catalog-owned stack, ECS service, target group, and current service state are verified. Removal requires a confirmation naming the deployment and stack resources, retains the ECR repository and image, and removes the local catalog entry only after CloudFormation confirms deletion. Cancellation can stop local monitoring while an AWS update or deletion continues, so refresh and inspect the saved record before retrying.

新部署會建立獨立的 CloudFormation 堆疊，不會搜尋或接管其他資源。Activity 只會在本機記錄的堆疊、ECS 服務、目標群組及即時狀態核對成功後，才提供啟動、停止、重新啟動、更新映像、複製為新部署、檢視近期日誌及移除操作。移除前會列明部署名稱和資源，並保留 ECR 儲存庫及映像；只有確認堆疊刪除後才會移除本機記錄。取消本機監察時，AWS 更新或刪除仍可能繼續，因此重試前應重新整理並檢查記錄。

## Guides

- [Publish an image to ECR](docs/deployment/ecr-publishing.md)
- [Create a load-balanced service](docs/deployment/load-balanced-service.md)
- [Review locally managed deployments](docs/deployment/managed-deployments.md)
- [AWS profiles and IAM Identity Center](docs/security/aws-authentication.md)
- [Networking and access](docs/security/networking.md)
- [Costs and stack lifecycle](docs/security/costs-and-lifecycle.md)
- [Feature coverage and unfinished work](docs/completeness/feature-status.md)
- [Documentation source](docs/README.md)

## Build and package

The previous successful build produced `Setup.exe`, `RELEASES`, and `AwsAppDeployer-0.2.0-full.nupkg`. Candidate `f5dba470daea596f3efffba43e97d97e6dc6b341` stopped in the documentation PDF step because the API index was missing from the composed site. Candidates `f5dba470daea596f3efffba43e97d97e6dc6b341` and `ab53451680f377f0568505f54eb22784be422522` stopped in the PDF step for missing API output and hash-command resolution, respectively. Candidate `a98962b7b70ba97393bf52a4231df0757adc6335` generated the PDF but stopped in package-project restore because `PublishFolder` was not supplied. Candidate `f1d5c47dfc868f3f40543747f16b3daf7f988493` stopped with NU1005 after its locked-restore setting conflicted with the existing package lock. The current fix gives the package project a separate lockfile and restores it in locked mode; installer output remains unverified. Installation, launch, update, uninstall, and live AWS behavior remain unverified. The package toolchain has known SharpCompress advisories and a DeltaCompressionDotNet compatibility warning, detailed in HANDOFF.md and ROADMAP.md.

## Design and verification

The WPF shell now has a product-branded title bar with the ECR to ECS Fargate to load-balancer route, current AWS region, and native caption controls. Its local design reference is in design/topbar-handoff.md. The design-board canvas is unavailable in this development session. No built-interface inspection or screenshots are included, so layout and accessibility remain unverified. The broader feature and visual verification work remains open in ROADMAP.md.

<details>
<summary>Security notes</summary>

- The application reads named AWS profiles through the AWS SDK credential chain.
- ECR's short-lived Docker authorization value is passed to `docker login` through standard input and is not written to the application log.
- New tasks use private subnets and accept inbound traffic only from the load balancer security group.
- The load balancer is internet-facing. Without a supplied ACM certificate, it serves HTTP.
- CloudFormation termination protection is enabled for the created stack.
- The C# Status Hub client reads configuration from its trusted process environment. It does not store or display Status Hub credentials. Live Status Hub acceptance remains unverified.
- Private task subnets require NAT or ECR VPC endpoints for image pulls and log delivery.
- A deployment can create billable ECR, ECS, load-balancer, logging, and network resources.

</details>

<details>
<summary>Agent conversation vocabulary</summary>

## Agent conversation vocabulary

Agents working in this repository use the shared private conversation vocabulary defined in
the maintainer's canonical agent instructions for every reply, including chat prose, visible
reasoning, status lines, and task or session titles. Read those instructions and apply them
in full. They are deliberately not restated here, because this file is part of this
repository's public record.

That vocabulary never appears in anything published. Keep it out of commit messages, branch
names, code, code comments, test names, documentation, this file, issues, pull requests,
discussions, release notes, published sites, logs, and every other file in this repository.
Published writing uses ordinary professional English, and exact technical identifiers always
keep their literal spelling. The single documented public-safe exception is named in those
canonical instructions; do not infer any other.

Scan any text bound for a public surface against that vocabulary before publishing it. A
reviewer cannot tell a correct release note from a leaking one by reading it, so the scan is
a step, not a habit.

</details>
