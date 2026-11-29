# Service deployment

The service template places the load balancer in at least two public subnets and places Fargate tasks in at least two separate private subnets. It uses a security group that accepts application traffic only from the load balancer security group.

Provide the VPC, subnet IDs, container port, health-check path, and optional regional ACM certificate ARN. Private subnets need NAT or ECR and CloudWatch Logs VPC endpoints. The current implementation creates new stacks only and enables termination protection.
