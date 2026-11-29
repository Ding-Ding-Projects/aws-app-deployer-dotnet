# Security policy

## Reporting

Report a security issue through the repository's GitHub Security Advisories feature. Include the affected version, the smallest reproducible description, and any relevant advisory identifier. Do not include AWS credentials or customer data.

## Deployment safeguards

The application uses named AWS profiles, short-lived ECR registry authorization, private task subnets, a load-balancer-only task ingress rule, and CloudFormation termination protection. These controls do not replace review of VPC routes, IAM policy, certificate selection, image provenance, or expected AWS charges.

The installer toolchain currently restores `SharpCompress 0.17.1` through Squirrel.Windows 2.0.1. NuGet reports three moderate advisories. The package is being kept out of the desktop runtime dependency set while a compatible installer-tool mitigation is assessed. Installer security remains unverified.
