# AWS profiles and IAM Identity Center

The desktop tool asks for a named AWS profile and region. It resolves credentials through the AWS SDK default profile store and supports profiles backed by IAM Identity Center when the AWS SDK SSO and SSO OIDC components are available.

For IAM Identity Center, sign in with the AWS CLI before launching a publishing or deployment action:

```powershell
aws sso login --profile <profile>
```

The tool does not ask for access keys, store credentials in project settings, or print secret values. The ECR authorization value is short-lived and is sent to the Docker CLI through standard input.

Use a least-privileged profile that can publish to ECR, describe and update the stack resources, inspect and update the catalog-owned ECS service through stack updates, read the stack-owned CloudWatch log group, and remove a recorded stack after confirmation. Removal needs permission to change termination protection and delete the exact stack. The application checks stack tags, outputs, service, target group, and log group against the local catalog before enabling lifecycle operations. The current CloudFormation template also creates an IAM task execution role, so the deployment profile must be allowed to create the specified role and pass it to ECS.

請使用權限最少的設定檔，並只授予發布至 ECR、檢查及更新已記錄堆疊、查看 ECS 服務、讀取堆疊日誌群組，以及在確認後移除指定堆疊所需的權限。移除操作需要變更終止保護並刪除確切堆疊的權限。應用程式會在提供生命週期操作前，把堆疊標籤、輸出、服務、目標群組及日誌群組與本機目錄核對。CloudFormation 範本亦會建立 IAM 工作執行角色，因此部署設定檔需要建立該角色並傳遞給 ECS 的權限。
