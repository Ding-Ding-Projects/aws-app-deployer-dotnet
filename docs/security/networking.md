# Networking and security groups

The load balancer is internet-facing and belongs in public subnets. ECS tasks use private subnets with public IP assignment disabled. The task security group accepts the configured container port only from the load balancer security group. The load-balancer security group accepts public HTTP and HTTPS traffic.

Private task subnets must have outbound access for ECR image pulls and CloudWatch Logs. Provide NAT or the required VPC endpoints. The current application accepts subnet IDs directly and does not yet inspect their VPC, route table, Availability Zone, network ACL, or endpoint configuration before submitting the stack.

An ACM certificate is optional in the current template. Without one, the endpoint is HTTP. A valid certificate enables HTTPS and an HTTP-to-HTTPS redirect. Review the exposed endpoint and data-handling requirements before deployment.
