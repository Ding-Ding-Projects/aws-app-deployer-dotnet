# AWS App Deployer overview

AWS App Deployer is a C# Windows desktop tool for copying container images into Amazon ECR and creating an ECS Fargate service behind an Application Load Balancer.

The current workflow verifies a named AWS profile, builds from a local Dockerfile or pulls an existing image, pushes to ECR, and creates a new protected CloudFormation stack. Existing-stack updates and removal are not enabled. No live deployment has been verified.
