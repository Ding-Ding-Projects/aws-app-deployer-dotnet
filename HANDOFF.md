# Handoff

## Current source state

- Current built candidate: `801f538ff2fdf397c1f80bb5d2d869659e75c2b9`. The root build and installer packaging completed. Its PDF contains 212 phone-size pages at 270 x 480 points, 150 named destinations, 298 internal links, and 123 external links. The PDF is 1,449,802 bytes with SHA-256 `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`.
- The page 16 feature-status table still clips the final character of the `REQ-005` title. The HTML table transformation now wraps each cell's original child nodes in a shrinkable value container with wrapping enabled. This source correction has not been rebuilt; the issue remains open pending a source-bound PDF check.
- The deployment form also accepts a desired Fargate task count from 1 to 10 and includes it in the final cost review. CloudFormation receives the selected count instead of a fixed value. This additional source change has not been built or exercised.
- Activity source now provides start, stop, restart, same-stack image update, duplicate-as-new, recent log retrieval, and confirmation-gated removal. Before offering actions it verifies the exact saved CloudFormation stack, ownership tags, service, target group, log group, and live service state. Updates are submitted through the recorded stack; removals retain the ECR repository and image and delete the local record only after stack deletion is confirmed. These lifecycle controls and the CloudWatch Logs dependency have not been built or exercised.
- 同一個 Activity 流程已加入啟動、停止、重新啟動、原堆疊映像更新、複製為新部署、檢視近期日誌及確認後移除。提供操作前會核對已記錄的 CloudFormation 堆疊、擁有權標籤、服務、目標群組、日誌群組及即時服務狀態。更新只提交至已記錄堆疊；移除會保留 ECR 儲存庫和映像，並在確認刪除後才刪除本機記錄。相關控制和 CloudWatch Logs 套件尚未建置或操作驗證。
- The earlier source `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9` failed compilation with 21 errors and 0 warnings because `DeploymentCatalog.cs` lacked `using System.IO;`. That directive was added before the successful build of source `801f538ff2fdf397c1f80bb5d2d869659e75c2b9`.
- The catalog is intended to record only deployments created by the application after service, target-group, and endpoint health checks pass. It stores no AWS credentials. Activity opens the saved endpoint and has a live-health action for the recorded ECS service, target group, and endpoint. Only successful checks update the saved counts and timestamp. Start, stop, restart, update, duplicate, logs, and removal remain unimplemented.
- The task-specific deployment guide, static documentation article, README, pending wiki source, roadmap, and this handoff have been updated for the catalog behavior and its limits. These documentation changes have not been composed or deployed.

- Public repository: Ding-Ding-Projects/aws-app-deployer-dotnet.
- Public main and the live documentation source are at 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer.
- The current built source candidate is `801f538ff2fdf397c1f80bb5d2d869659e75c2b9`. Its root build and installer packaging completed, but the PDF has a page 16 title-wrapping defect. A new source correction is in progress and remains unbuilt.
- The app source includes ECR image publishing, ECS Fargate and Application Load Balancer CloudFormation stack creation, target health polling, Status Hub reporting, build provenance, documentation updates, and the branded top bar.
- The top bar has a product mark, ECR to ECS Fargate to load-balancer route, live region label, and native caption controls. A local design handoff is in design/topbar-handoff.md.
- The design-board canvas is unavailable in this development session. The local reference is not a reviewed board and does not prove the built interface.
- Public documentation is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The complete article and wiki inventory is not verified, and the GitHub Wiki has no first page.
- The Windows composer read UTF-8 source using the default encoding and generated mojibake in local Cantonese labels. scripts/compose-site.ps1 now specifies UTF-8 reads; the generated site has not yet been rebuilt from this fix. No current content update has been deployed.
- The 121-item feature inventory still has many unfinished items. No feature is waived.
- No AWS credentials were entered and no cloud resources were created.

## Build and packaging state

- Build through build.bat succeeded at commit 6b7e3f4dbe9248319e7ef2829dea379f76b9f85b on 2026-11-29T14:37:42.9716355+00:00 with 0 warnings and 0 errors.
- At source `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9`, `build-installer.bat` exited 1 with 21 compiler errors and 0 warnings. Adding `using System.IO;` corrected the unresolved types. The later source `801f538ff2fdf397c1f80bb5d2d869659e75c2b9` compiled and packaged successfully. Its PDF is 212 pages at 270 x 480 points, with 150 named destinations, 298 internal links, and 123 external links. It is 1,449,802 bytes with SHA-256 `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`; page 16 still clips the final character of the `REQ-005` title.
- Installer packaging at source b5816f19b2c5bfef25020dfefb3400bcfd989c26 completed the root build with 0 warnings and 0 errors, composed the static documentation, and produced the installer outputs.
- At source f5dba470daea596f3efffba43e97d97e6dc6b341, the application compile succeeded with 0 warnings and 0 errors. The PDF step then stopped because `docs/api/README.md` had no generated `_site/docs/api/README.html`; the installer entrypoint exited 1 before Squirrel packaging, so that source has no installer outputs.
- At source ab53451680f377f0568505f54eb22784be422522, application compilation and documentation composition succeeded, but the PDF step stopped because the invoked PowerShell host could not resolve `Get-FileHash`. The installer entrypoint exited 1 before PDF or installer outputs.
- At source a98962b7b70ba97393bf52a4231df0757adc6335, the PDF was generated at `output/pdf/AwsAppDeployer-Documentation-0.2.0.pdf` with 149 articles, 5 prepared wiki pages, 1423367 bytes, and SHA-256 `1BEA29A74C2D15322BEECCCB98CB56DCAD930DD534604CB41DE0B369E0709203`. PDF link and layout verification remains pending. Installer packaging then stopped with MSB5029 because the package-project restore omitted `PublishFolder`; no installer outputs were produced for this source.
- At source f1d5c47dfc868f3f40543747f16b3daf7f988493, the PDF was generated with 149 articles and 5 prepared wiki pages, 1428248 bytes, and SHA-256 `405BEAD599A16477E5B35ABA70E6B941E5B50B7546D9C848072652930BCA0D6F`. Installer restore then failed with NU1005 because `RestorePackagesWithLockFile=false` conflicted with an existing lock file. No installer outputs were produced for this source.
- The failed restore temporarily removed runtime-specific entries from the two application lockfiles. Those incidental changes were restored to the committed lockfile bytes. The current work uses a locked win-x64 restore, a dedicated Squirrel tools lockfile, and an API category copy in the site composer.
- Setup.exe is 64932352 bytes, version 0.2.0, SHA-256 4B35BB699B95627F9A197CE1D261D7200E6B967F8B57D0DC2ED2F8FE2DC7CEA6.
- RELEASES is 84 bytes, SHA-256 847B0B2E80EA5AFF4788715ADF9F79DCF3E10B999B5F404317F00B28BE9A3095. Its SHA-1 and byte count match the full nupkg.
- AwsAppDeployer-0.2.0-full.nupkg is 64027137 bytes, SHA-256 DD31609D5E7401BBA7E5E85C6376647883E5A4C9DAC33A1B012D1A02ECA87AB0.
- AwsAppDeployer.0.2.0.nupkg is 63895819 bytes, SHA-256 A92E009ADB621FF1E75F601E2612DB7E44DBF322781E10EDBFD51B40ED618F9F.
- The self-contained publish executable is 65511761 bytes, SHA-256 8A7AB869F760F758D37EF6FB4C90912D65E4A5EB0B705B2C6C6D606CBD9DDB75.
- scripts/package-squirrel.ps1 verifies the Setup.exe header and version, the single RELEASES entry, its full-package SHA-1 and byte count, and output SHA-256 values. The f1d5c47 run stopped before Squirrel packaging, so output verification remains pending.
- Packaging restore reported NU1902 advisories for SharpCompress 0.17.1 and a NU1701 compatibility warning for DeltaCompressionDotNet 1.1.0. No mitigation is verified. The application runtime does not reference Squirrel.Windows.
- No application test suite, installer installation, live AWS deployment, or built-interface screenshots were run in this task pass.

## Remaining work

1. Export and scan the updated public documentation, then preserve the custom package lockfile and locked restore fix.
2. Rebuild through build-installer.bat against the exact next source commit, then verify the API page, PDF inventory, page size, contents links, internal anchors, and Squirrel outputs.
3. Integrate the completed task into public main, verify the live documentation and exact homepage setting, and publish the normal release with its assets.
4. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
5. Preserve the design-board and built-interface verification gaps. Do not claim visual acceptance from source inspection.
