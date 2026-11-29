# AWS App Deployer overview

AWS App Deployer is a C# Windows desktop tool for copying container images into Amazon ECR and creating an ECS Fargate service behind an Application Load Balancer.

The current workflow verifies a named AWS profile, builds from a local Dockerfile or pulls an existing image, pushes to ECR, and creates a new protected CloudFormation stack. Activity lifecycle controls operate only on exact locally recorded stacks after ownership and live-state checks. Source supports updating an owned stack, scaling its service, retrieving recent owned log output, preparing a duplicate for a new review, and removing a stack after explicit confirmation. No live deployment or lifecycle action has been verified.

目前流程會核實 AWS 設定檔、由本機 Dockerfile 建置或拉取映像、推送到 ECR，再建立新的受保護 CloudFormation 堆疊。Activity 只會在擁有權及即時狀態核對成功後，提供本機目錄中堆疊的生命週期操作。源碼支援更新已記錄堆疊、調整服務工作數量、檢視日誌、複製設定以建立新部署，以及經確認後移除堆疊。即時部署和生命週期操作尚未驗證。
