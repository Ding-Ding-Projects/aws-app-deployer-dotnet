# Create an ECS service behind an Application Load Balancer

## Prepare the network

Select one VPC and at least two public subnets in separate Availability Zones for the load balancer. Select at least two different private subnets in the same VPC for Fargate tasks. Private subnets need NAT egress or the required ECR and CloudWatch Logs VPC endpoints so tasks can pull their image and deliver logs.

## Configure the service

Publish the image to ECR first. Then provide the service name, container port, health-check path, VPC identifier, public subnets, private subnets, and an ACM certificate ARN when HTTPS is required. The first deployment uses 0.25 vCPU and 0.5 GiB memory with one task.

Before submission, the application asks for confirmation and lists the resources the new CloudFormation stack will create. The template creates a public Application Load Balancer, listener, target group, security groups, ECS cluster and service, Fargate task definition, execution role, and log group. The service security group only accepts the configured container port from the load balancer security group. Stack termination protection is enabled.

## HTTP and HTTPS

Without a certificate ARN, the load balancer returns an HTTP endpoint. With a valid regional ACM certificate ARN, it creates an HTTPS listener and redirects HTTP requests to HTTPS. The ACM certificate must already exist in the selected region.

## Recovery and lifecycle

This implementation creates new stacks only. It refuses an existing stack name and does not update, adopt, or delete stacks. It waits up to 90 minutes for CloudFormation to complete, then checks the ECS service, target group, and configured application health endpoint for up to 20 minutes. It reports a healthy endpoint only when the desired task count is running, no task remains pending, the target group has enough healthy targets, and the health path responds with HTTP 200 through 399. A failed or timed-out health check leaves the termination-protected stack in place and returns an explicit unverified state.

No real deployment has been run for this source candidate. The health-reporting path still needs confirmation against a real VPC, subnet route table, ACM certificate, and ECS service before the URL can be treated as verified.
