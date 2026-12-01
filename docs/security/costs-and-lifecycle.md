# Costs and stack lifecycle

Creating a stack may incur charges for the Application Load Balancer, running Fargate tasks, ECR storage, CloudWatch Logs, and network egress. The desktop confirmation explains these resource categories but does not estimate a price.

New deployments allow a desired task count from 1 to 10 and enable CloudFormation termination protection. Activity controls can stop a catalog-owned service at zero tasks, start it at its saved count, restart it, update its image within the same stack, or remove the exact stack after confirmation. Duplicate prepares a separate new stack; it does not change the original. Actions are available only after ownership identifiers and live service state match the local catalog. ECR repositories and images remain after stack removal, while the stack-owned CloudWatch log group and its logs are deleted. Cost estimation and billing alarms are not implemented.

新部署可設定 1 至 10 個工作數量，並啟用 CloudFormation 終止保護。Activity 可把目錄內服務停止至零個工作、按已記錄數量重新啟動、重新啟動服務、在同一堆疊更新映像，或在確認後移除確切堆疊。複製只會準備另一個新堆疊，不會更改原部署。只有在擁有權識別碼及即時服務狀態與本機目錄吻合後，才會提供操作。移除後 ECR 儲存庫和映像會保留，但堆疊擁有的 CloudWatch Logs 群組及日誌會刪除。費用估算和帳單警示仍未實作。

Verify the stack status and target-group health in AWS after creation. A successful CloudFormation operation means the stack reached `CREATE_COMPLETE`; it does not prove that the application returned healthy responses or that the service is safe to share.
