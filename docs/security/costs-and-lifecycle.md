# Costs and stack lifecycle

Creating a stack may incur charges for the Application Load Balancer, running Fargate tasks, ECR storage, CloudWatch Logs, and network egress. The desktop confirmation explains these resource categories but does not estimate a price.

The current deployment uses one task and enables CloudFormation termination protection. Existing stacks are not modified or deleted. Stack update, adoption, teardown, cost estimation, and billing alarms are not implemented yet.

Verify the stack status and target-group health in AWS after creation. A successful CloudFormation operation means the stack reached `CREATE_COMPLETE`; it does not prove that the application returned healthy responses or that the service is safe to share.
