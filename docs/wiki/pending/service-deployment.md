# Service deployment

The service template places the load balancer in at least two public subnets and places Fargate tasks in at least two separate private subnets. It uses a security group that accepts application traffic only from the load balancer security group.

Provide the VPC, subnet IDs, container port, desired task count, health-check path, and optional regional ACM certificate ARN. Private subnets need NAT or ECR and CloudWatch Logs VPC endpoints. New stacks enable termination protection; lifecycle operations are limited to records whose stack, service, and target-group identifiers match live AWS state.

After a service passes the ECS task, load-balancer target, and application endpoint checks, the desktop application records its stack and last verified health values in a local catalog. The Activity view can reopen the endpoint, run a fresh health check, start, stop, restart, update the image, prepare a duplicate as a new reviewed stack, view recent logs, and remove the validated stack after a confirmation naming the exact deployment and removed resources. Each lifecycle action is restricted to catalog entries whose stack, ECS service, and target-group identifiers match live AWS data. ECR repositories and images are retained when a stack is removed. These source changes have not been verified against a live AWS account. See the [managed deployment guide](../../deployment/managed-deployments.md).

服務通過 ECS 工作、負載平衡器目標及應用程式端點檢查後，桌面應用程式會將堆疊和最後一次成功健康檢查記錄到本機目錄。Activity 可重新開啟端點、檢查即時健康狀態、啟動、停止、重新啟動、更新映像、準備另一個需審核的新部署、檢視近期日誌，以及在確認確切部署和資源後移除堆疊。每項操作都限定於識別碼與即時 AWS 狀態相符的目錄記錄。刪除堆疊時會保留 ECR 儲存庫和映像。這些源碼尚未連接即時 AWS 帳戶驗證。
