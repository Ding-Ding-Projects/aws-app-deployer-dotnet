# AWS profiles and IAM Identity Center

The desktop tool asks for a named AWS profile and region. It resolves credentials through the AWS SDK default profile store and supports profiles backed by IAM Identity Center when the AWS SDK SSO and SSO OIDC components are available.

For IAM Identity Center, sign in with the AWS CLI before launching a publishing or deployment action:

```powershell
aws sso login --profile <profile>
```

The tool does not ask for access keys, store credentials in project settings, or print secret values. The ECR authorization value is short-lived and is sent to the Docker CLI through standard input.

Use the least-privileged profile that can perform the requested ECR and CloudFormation operations. The current CloudFormation template also creates an IAM task execution role, so the deployment profile must be allowed to create the specified role and pass it to ECS.
