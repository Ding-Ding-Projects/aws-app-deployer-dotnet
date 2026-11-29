# AWS App Deployer

AWS App Deployer is a C# Windows desktop tool for copying container images into Amazon ECR and creating an Amazon ECS Fargate service behind an Application Load Balancer.

**Development status:** the source implements ECR image publishing and new ECS/Fargate stack creation behind an Application Load Balancer. The current candidate adds ECS service, target-group, and application health polling, a deployment-specific custom title bar, build provenance metadata, and a Status Hub client. The latest root build succeeded at commit 1d7011362cff9a0a155f8864c2a5b18e19085a9f with 1 nullable warning in the worktree inventory. The executable was produced, and a source correction for that warning is in the working tree but has not been rebuilt. No AWS resources have been created. The 121-item feature coverage record contains many incomplete product and repository requirements.

## Quick start

1. Install Docker Desktop and sign in to AWS with a named profile. For IAM Identity Center, sign in with `aws sso login --profile <profile>`.
2. Run `build.bat` to compile the desktop project.
3. Start the application from `src/AwsAppDeployer/bin/Release/net10.0-windows/AwsAppDeployer.exe`.
4. Verify the AWS profile and region, then build from a local `Dockerfile` or enter an image reference that Docker can pull.
5. Publish the image to a private ECR repository.
6. Enter one VPC, at least two public load-balancer subnets, at least two separate private task subnets, the container port, and the health-check path.
7. Review the billable resources and confirm stack creation. Use an ACM certificate to enable HTTPS and redirect HTTP to HTTPS.

The initial release supports creating a new CloudFormation stack. It does not update, adopt, or remove existing stacks. Cancellation stops local monitoring, but a stack already submitted to CloudFormation may continue. Inspect its status before retrying.

## Guides

- [Publish an image to ECR](docs/deployment/ecr-publishing.md)
- [Create a load-balanced service](docs/deployment/load-balanced-service.md)
- [AWS profiles and IAM Identity Center](docs/security/aws-authentication.md)
- [Networking and access](docs/security/networking.md)
- [Costs and stack lifecycle](docs/security/costs-and-lifecycle.md)
- [Feature coverage and unfinished work](docs/completeness/feature-status.md)
- [Documentation source](docs/README.md)

## Build and package

Run `build.bat` for the desktop build. Run `build-installer.bat` to build and package the Squirrel.Windows installer. The earlier 0.1.0 baseline produced Setup.exe, RELEASES, and a full package. The current committed candidate produced an application executable with one compiler warning; the warning correction in the working tree needs a rebuild. The installer has not been built for this version, and installation, launch, update, and uninstall behavior remain unverified. The packaging tool has a transitive dependency with unresolved security advisories, recorded in `HANDOFF.md` and `ROADMAP.md`.

## Design and verification

The WPF shell now has a product-branded title bar with the ECR to ECS Fargate to load-balancer route, current AWS region, and native caption controls. Its local design reference is in design/topbar-handoff.md. The design-board canvas is unavailable in this development session. No built-interface inspection or screenshots are included, so layout and accessibility remain unverified. The broader feature and visual verification work remains open in ROADMAP.md.md`.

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
