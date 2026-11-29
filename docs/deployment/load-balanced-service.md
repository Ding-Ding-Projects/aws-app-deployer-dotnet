# Create an ECS service behind an Application Load Balancer

## Prepare the network

Select one VPC and at least two public subnets in separate Availability Zones for the load balancer. Select at least two different private subnets in the same VPC for Fargate tasks. Private subnets need NAT egress or the required ECR and CloudWatch Logs VPC endpoints so tasks can pull their image and deliver logs.

## Configure the service

Publish the image to ECR first. Then provide the service name, container port, health-check path, VPC identifier, public subnets, private subnets, and an ACM certificate ARN when HTTPS is required. The first deployment uses 0.25 vCPU and 0.5 GiB memory with one task.

Before submission, the application asks for confirmation and lists the resources the new CloudFormation stack will create. The template creates a public Application Load Balancer, listener, target group, security groups, ECS cluster and service, Fargate task definition, execution role, and log group. The service security group only accepts the configured container port from the load balancer security group. Stack termination protection is enabled.

## HTTP and HTTPS

Without a certificate ARN, the load balancer returns an HTTP endpoint. With a valid regional ACM certificate ARN, it creates an HTTPS listener and redirects HTTP requests to HTTPS. The ACM certificate must already exist in the selected region.

## Recovery and lifecycle

This first implementation creates new stacks only. It refuses an existing stack name and does not update, adopt, or delete stacks. The application waits up to 90 minutes for CloudFormation to complete. If the local operation is cancelled after stack submission, CloudFormation may continue. Check the stack in AWS before attempting another deployment.

The source build has not been tested against a real VPC, subnet route table, ACM certificate, or ECS service. Confirm the target-group health and application endpoint in AWS before sharing the URL.
