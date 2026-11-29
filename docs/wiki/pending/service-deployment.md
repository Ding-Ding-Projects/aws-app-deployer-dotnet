# Service deployment

The service template places the load balancer in at least two public subnets and places Fargate tasks in at least two separate private subnets. It uses a security group that accepts application traffic only from the load balancer security group.

Provide the VPC, subnet IDs, container port, health-check path, and optional regional ACM certificate ARN. Private subnets need NAT or ECR and CloudWatch Logs VPC endpoints. The current implementation creates new stacks only and enables termination protection.

After a service passes the ECS task, load-balancer target, and application endpoint checks, the desktop application records its stack and last verified health values in a local catalog. The Activity view can reopen the saved endpoint and run a fresh health check against the recorded ECS service, target group, and application endpoint. The catalog only records successful checks. Start, stop, update, duplicate, log retrieval, and removal remain unavailable. See the [managed deployment guide](../../deployment/managed-deployments.md).
