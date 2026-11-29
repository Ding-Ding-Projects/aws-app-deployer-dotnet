# Review a managed deployment

## What appears in the list

After a new service reaches the application's success criteria, the desktop application records its stack identity, selected profile and region, image URI, network choices, service URL, task counts, and health-check result in a local JSON catalog under the current user's local application data directory. The catalog contains no AWS access keys or session credentials.

The Activity view displays only records written after successful deployment by this application. It does not discover or adopt resources from the account. Select **Open endpoint** to open the saved HTTP or HTTPS address in the system browser.

## Refresh and health state

Refresh reads the local catalog, then checks the exact saved stack, service, target group, and application endpoint with the recorded profile and region before enabling lifecycle actions. The task count and health timestamp are the last successful values. **Check live health** performs a fresh endpoint check and updates the catalog only when task counts, target health, and the endpoint all meet the success criteria. A failed check reports the observed service or endpoint condition and leaves the previous successful health record unchanged.

Catalog writes use a temporary file and replace the destination after serialization. If the catalog cannot be read or saved, the application reports the local-history issue separately from AWS service health and preserves the existing catalog contents.

## Lifecycle actions and ownership

Before enabling a lifecycle action, the Activity view reads the exact saved CloudFormation stack, checks its ownership tags and saved outputs, verifies the recorded ECS service and its target-group attachment, verifies the target-group identifier, then checks current ECS and target health. If an identifier differs, the stack is changing, credentials are unavailable, or a service read fails, the row shows the reason and disables every lifecycle action. Each action repeats ownership and state validation immediately before changing AWS.

- **Start** restores the deployment's saved positive task count through a CloudFormation update, then waits for running tasks, healthy targets, and the application endpoint.
- **Stop** updates the same stack to zero desired tasks. It preserves the stack, log group, ECR repository, published image, and the saved positive count used by Start.
- **Restart** updates the service to zero tasks, waits for tasks to stop, then restores the saved count and waits for health.
- **Update image** is enabled after a different image was published in the deployment's saved profile and region. It updates only the validated stack and records the new image only after health succeeds.
- **Duplicate** copies the saved settings into a new deployment form with an unused name drawn from the local catalog. It does not alter the original or create resources; the separate review and confirmation creates the new stack.
- **View recent logs** reads up to 500 events from the previous hour in the verified stack-owned log group. It displays them locally and does not write log content to the catalog or operation log.
- **Remove deployment** requires a confirmation naming the exact local record and stack. It deletes that catalog-owned CloudFormation stack and its tasks, ECS resources, load balancer, listener, target group, security groups, execution role, log group, and log data. The ECR repository and published image are retained. The catalog entry is removed only after stack deletion is confirmed.

The application never discovers or adopts resources outside the local catalog. If an action is canceled or fails, the previous catalog record remains. CloudFormation may continue an update or deletion after local monitoring is canceled; the record stays available for another live state check and is never removed before successful deletion confirmation.

操作前，Activity 會先核對本機目錄中的 CloudFormation 堆疊、ECS 服務、目標群組、日誌群組及即時狀態。啟動會恢復先前保存的工作數量；停止會將工作數量調至零；重新啟動會先停止，再恢復原數量。更新映像只會變更已核實的堆疊；複製會把設定載入新部署表單，仍須另外審核確認。近期日誌只在本機顯示。移除會要求確認確切部署和堆疊資源，保留 ECR 儲存庫及映像，並在確認刪除後才移除目錄記錄。取消或失敗時會保留先前目錄資料；AWS 操作可能在本機監察停止後繼續。

## Verification state

Source now records a deployment only after ECS desired-count and pending-count checks, load-balancer target health, and an HTTP response from the configured health path pass. The Activity lifecycle controls, ownership verification, local log display, confirmation-gated removal, and catalog migration are implemented in source. They have not been rebuilt or exercised against AWS. Catalog persistence, browser launching, lifecycle actions, health refresh, and real account behavior remain unverified.
