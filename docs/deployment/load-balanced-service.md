# Create an ECS service behind an Application Load Balancer

## Prepare the network

Select one VPC and at least two public subnets in separate Availability Zones for the load balancer. Select at least two different private subnets in the same VPC for Fargate tasks. Private subnets need NAT egress or the required ECR and CloudWatch Logs VPC endpoints so tasks can pull their image and deliver logs.

Before creating a stack, the application makes read-only EC2 API checks in the selected region. Every selected subnet must exist, be available, belong to the selected VPC, and appear only once across both lists. Public and private selections must each span at least two Availability Zones. For every public load-balancer subnet, the application resolves its effective route table, including the VPC main route table when there is no explicit subnet association, and requires an active `0.0.0.0/0` route whose target is an internet gateway. A missing, inactive, blackhole, or non-internet-gateway default route stops submission before CloudFormation creates anything. These checks require the selected profile to allow `ec2:DescribeSubnets` and `ec2:DescribeRouteTables`; they do not change network resources. See the [DescribeSubnets API](https://docs.aws.amazon.com/AWSEC2/latest/APIReference/API_DescribeSubnets.html) and [DescribeRouteTables API](https://docs.aws.amazon.com/AWSEC2/latest/APIReference/API_DescribeRouteTables.html).

建立堆疊前，應用程式會在所選區域呼叫唯讀 EC2 API。每個已選子網都必須存在、處於可用狀態、屬於所選 VPC，而且不得在兩個清單重複。公用及私用子網清單各自必須橫跨至少兩個可用區。每個負載平衡器公用子網都會解析其有效路由表；若子網沒有明確關聯，則使用 VPC 主路由表。路由表必須包含一條狀態為 active、目的地為 `0.0.0.0/0` 且目標為網際網路閘道的路由。若預設路由缺失、非 active、處於 blackhole 狀態或目標不是網際網路閘道，應用程式會在 CloudFormation 建立任何資源前停止提交。所選 profile 必須允許 `ec2:DescribeSubnets` 及 `ec2:DescribeRouteTables`；這些檢查不會修改網絡資源。請參閱 [DescribeSubnets API](https://docs.aws.amazon.com/AWSEC2/latest/APIReference/API_DescribeSubnets.html) 及 [DescribeRouteTables API](https://docs.aws.amazon.com/AWSEC2/latest/APIReference/API_DescribeRouteTables.html)。

## Configure the service

Publish the image to ECR first. Then provide the service name, container port, desired Fargate task count from 1 to 10, health-check path, VPC identifier, public subnets, private subnets, and an ACM certificate ARN when HTTPS is required. Each task uses 0.25 vCPU and 0.5 GiB memory. The final review includes the selected task count because each running task adds compute and network charges.

Before submission, the application asks for confirmation and lists the resources the new CloudFormation stack will create. The template creates a public Application Load Balancer, listener, target group, security groups, ECS cluster and service, Fargate task definition, execution role, and log group. The service security group only accepts the configured container port from the load balancer security group. Stack termination protection is enabled.

## HTTP and HTTPS

Without a certificate ARN, the load balancer returns an HTTP endpoint. With a valid regional ACM certificate ARN, it creates an HTTPS listener and redirects HTTP requests to HTTPS. The ACM certificate must already exist in the selected region.

## Recovery and lifecycle

New deployments refuse an existing stack name. After creation, the Activity view provides start, stop, restart, image update, duplicate-as-new, recent log retrieval, and removal actions only for locally recorded stacks whose ownership tags, outputs, ECS service, and target-group identifiers match the catalog. All actions recheck current AWS state immediately before submission. Removal requires a confirmation naming the exact deployment and resources; it retains the ECR repository and image, and removes the catalog record only after CloudFormation confirms deletion.

Creation and start operations wait up to 90 minutes for CloudFormation to complete, then check the ECS service, target group, and configured application health endpoint for up to 20 minutes. An operation reports a healthy endpoint only when the desired task count is running, no task remains pending, the target group has enough healthy targets, and the health path responds with HTTP 200 through 399. A failed or timed-out health check leaves the termination-protected stack in place and returns an explicit unverified state. Update and deletion may continue in AWS after local monitoring is canceled; the prior catalog data remains until a successful operation is confirmed.

建立或啟動服務後，應用程式會檢查 CloudFormation、ECS 服務、目標群組及應用程式健康端點。Activity 的啟動、停止、重新啟動、映像更新、複製、近期日誌及移除操作只會套用於識別碼與本機目錄吻合的堆疊。移除前必須確認確切部署和將刪除的資源；ECR 儲存庫及映像會保留。這些生命週期操作尚未透過即時 AWS 部署驗證。

No real deployment or lifecycle action has been run for the current source candidate. The health-reporting and ownership checks still need confirmation against a real VPC, subnet route table, ACM certificate, ECS service, and target group before any endpoint or lifecycle result can be treated as verified.

The subnet preflight is source-only and has not been built or exercised against an account. It validates subnet presence, availability, VPC membership, duplicate selection, Availability Zone spread, and active public internet-gateway default routes before stack creation. Do not treat source implementation as proof that the configured profile has the required EC2 read permissions or that a real network passes these checks.
