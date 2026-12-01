# Security and recovery

Credentials come from local named AWS profiles. The tool does not store account credentials in source or application preferences. Image registry authorization is short-lived and is passed to Docker through standard input.

CloudFormation may continue after the desktop operation is cancelled if the request was already submitted. Before enabling lifecycle actions, the application checks the exact catalog stack, ownership tags, saved outputs, ECS service, and target group. It never discovers or adopts resources outside the catalog. Stack updates and deletion can continue after local monitoring is canceled; saved catalog data is retained until the operation and any requested health check are confirmed. Removal requires exact confirmation, deletes the stack-owned log group and logs, retains the ECR repository and image, and removes the local entry only after CloudFormation confirms deletion. Live AWS behavior remains unverified.

CloudFormation 操作提交後，即使桌面停止監察，AWS 仍可能繼續處理。啟用生命週期控制前，應用程式會核對確切目錄堆疊、擁有權標籤、輸出值、ECS 服務及目標群組，並且不會搜尋或接管目錄以外的資源。取消監察後，本機目錄資料會保留。移除需要確認確切部署，會刪除堆疊擁有的日誌群組及日誌，保留 ECR 儲存庫及映像，並只在 CloudFormation 確認刪除後移除本機記錄。即時 AWS 行為尚未驗證。
