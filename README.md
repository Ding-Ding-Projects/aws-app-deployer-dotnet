# AWS App Deployer

AWS App Deployer is a C# Windows desktop tool for copying container images into Amazon ECR and creating an Amazon ECS Fargate service behind an Application Load Balancer.

**Development status:** The last successful root build and installer packaging, at source `b5816f19b2c5bfef25020dfefb3400bcfd989c26`, produced version 0.2.0 with ECR publishing, ECS Fargate service creation, target-health polling, and a branded deployment title bar. Candidate `f5dba470daea596f3efffba43e97d97e6dc6b341` compiled with 0 warnings and 0 errors, then its PDF step stopped because `docs/api/README.md` had no generated page. Candidate `ab53451680f377f0568505f54eb22784be422522` composed the site and compiled the application, but PDF hashing stopped when the invoked PowerShell host could not resolve `Get-FileHash`. Candidate `a98962b7b70ba97393bf52a4231df0757adc6335` generated the PDF with 149 articles and 5 prepared wiki pages, then stopped in installer restore with MSB5029. The current working tree fixes that package restore and still needs a source-bound rebuild. Candidate `f1d5c47dfc868f3f40543747f16b3daf7f988493` also generated the PDF, then stopped with NU1005 because the package lock setting conflicted with an existing lock file. The current package-project lock path is being corrected. No AWS resources have been created. The 121-item feature coverage record contains many incomplete product and repository requirements.

## Quick start

1. Install Docker Desktop and sign in to AWS with a named profile. For IAM Identity Center, sign in with `aws sso login --profile <profile>`.
2. Run `build.bat` to compile the desktop project.
3. Start the application from `src/AwsAppDeployer/bin/Release/net10.0-windows/AwsAppDeployer.exe`.
4. Verify the AWS profile and region, then build from a local `Dockerfile` or enter an image reference that Docker can pull.
5. Publish the image to a private ECR repository.
6. Enter one VPC, at least two public load-balancer subnets, at least two separate private task subnets, the container port, and the health-check path.
7. Review the billable resources and confirm stack creation. Use an ACM certificate to enable HTTPS and redirect HTTP to HTTPS.

Successful service health checks are recorded in a local catalog under Activity. The catalog is limited to deployments created by this application; it does not discover or adopt resources. Use **Check live health** to refresh a saved entry through its selected profile, ECS service, target group, and endpoint. See the [managed deployment guide](docs/deployment/managed-deployments.md).

The initial release supports creating a new CloudFormation stack. It does not update, adopt, or remove existing stacks. Cancellation stops local monitoring, but a stack already submitted to CloudFormation may continue. Inspect its status before retrying.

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
