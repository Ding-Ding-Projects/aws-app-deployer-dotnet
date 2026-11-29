# Closeout prompt

Continue the complete C# deployment manager requested for `Ding-Ding-Projects/aws-app-deployer-dotnet`. The product publishes container images to Amazon ECR and creates ECS Fargate services behind an Application Load Balancer. The requested product-specific title bar remains in scope. Apply every applicable item in the 121-row product inventory, keep genuinely inapplicable items with specific reasons, and never describe incomplete behavior as finished.

## Source and current work

- Public `main` and the live documentation source are at `6c9b995e74423f7505beecfc93d518fcc1a76bf7`.
- Task ref `ai/feature/20261129-aws-deployer` is pushed through `eafb4b339929c5334726c4a1e8acbfc73e440081`.
- The latest source changes are local and uncommitted. They add a local catalog for deployments created by the product, an Activity view that lists and opens saved endpoints, and a live ECS, target-group, and endpoint health action. A failed health check leaves the last successful catalog record unchanged. Start, stop, restart, update, duplicate, log retrieval, and removal remain unavailable.
- The documentation PDF style source uses a zero-minimum flexible table value column so long titles can wrap. The build for source `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9` stopped during application compilation, so no PDF was produced for that source. The prior PDF for `eafb4b339929c5334726c4a1e8acbfc73e440081` visibly cuts off the final character of the `REQ-005` title in the page 15 feature-status table. The source correction has not been confirmed in a rebuilt PDF.
- The public export review found that `docs/deployment/managed-deployments.md` differs from the sanitized output. Correct the file with the documented exporter and read back the diff before staging. No public push has occurred for the current changes.

## Changed paths awaiting preservation

- `CHANGELOG.md`
- `CLOSEOUT_PROMPT.md`
- `HANDOFF.md`
- `README.md`
- `ROADMAP.md`
- `docs/completeness/feature-status.md`
- `docs/deployment/README.md`
- `docs/deployment/managed-deployments.md`
- `docs/site/index.html`
- `docs/site/site.js`
- `docs/wiki/pending/service-deployment.md`
- `scripts/build-docs-pdf.ps1`
- `src/AwsAppDeployer/MainWindow.xaml`
- `src/AwsAppDeployer/MainWindow.xaml.cs`
- `src/AwsAppDeployer/Models/ManagedDeployment.cs`
- `src/AwsAppDeployer/Services/DeploymentCatalog.cs`
- `src/AwsAppDeployer/Services/LoadBalancedStack.cs`

## Verification and remaining work

- The root build and Squirrel packaging completed for source `eafb4b339929c5334726c4a1e8acbfc73e440081`. For source `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9`, `build-installer.bat` exited 1 during compilation with 21 compiler errors and 0 warnings. Diagnostics name unresolved `System.IO` types in `src/AwsAppDeployer/Services/DeploymentCatalog.cs`. No PDF or installer artifacts were produced for `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9`. The missing `using System.IO;` directive is now added locally but remains unbuilt.
- The PDF for that earlier source has 209 phone-size pages at 270 x 480 points, 149 documentation records including five prepared wiki pages, 149 named destinations, 296 resolved internal links, 123 external links, and zero invalid internal links. The contents begin on page 2. The visual issue described above remains open in the built PDF.
- Package restore reported three moderate SharpCompress advisories and one DeltaCompressionDotNet compatibility warning. No mitigation is verified.
- The feature inventory currently records 97 Incomplete, 6 Partial, 9 In progress, 2 Pending, 1 Conditional, 1 Dormant, and 5 Not applicable items. No waiver is recorded.
- No AWS resources have been created. Installer installation and update behavior, live AWS operation, the built desktop interface, the complete feature inventory, public documentation deployment for the current changes, and GitHub Wiki publication remain incomplete or unverified.
- The current ultra-speed feature-or-fix release pass does not run product tests, linters, static analysis, reviews, or application captures. The PDF page review is document-render inspection, not application acceptance.
- The Status Hub record was not created because the Hub rejected the session update with HTTP 400, `Private emission metadata contains an unssupported field.` No retry of the unchanged request was made.

## Next steps

1. Finish the one-file public export correction, export every changed Markdown file, and run the complete publication-language scan before staging.
2. Review the exact task-owned paths, stage only those files, create a bilingual public-safe preservation commit, push the task ref, and read back the exact SHA. Run the required global-instructions synchronization once after the push.
3. Build `build-installer.bat` against the exact corrected source SHA. Confirm compilation completes before checking whether PDF and installer outputs were produced. Then read back available outputs, verify hashes, and inspect PDF page 15 to confirm the full `REQ-005` title is visible.
4. Continue the complete product scope. Keep all unfinished inventory items visible. Do not publish a release or call the application complete while the requested scope or required product items remain unfinished.
5. Integrate completed work into public `main`, verify the GitHub Pages deployment and homepage field, publish the normal release with source-bound assets, and keep issue #1 and Discussion #2 current. No PR or current-source deployment exists yet.

The last known project issue is open at https://github.com/Ding-Ding-Projects/aws-app-deployer-dotnet/issues/1. The rolling progress Discussion is https://github.com/Ding-Ding-Projects/aws-app-deployer-dotnet/discussions/2.
