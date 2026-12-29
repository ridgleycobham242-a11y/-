# STRIKE-ZERO · Unity 6000.0.85f2 / URP 17.0.3

## 交付范围

这是一个可编译的 **演示工程与构建/截图流水线修复版**，不是已验收的完整游戏。它包含 Strike 和一个 AILE 数据资产、四个 Striker Pack 数据资产（模型未全配齐）、两个预览敌人的场景节点、真实 GLB + 地球/银河背景及一份 Player 生成器；正常战斗 loop、其余 Boss 与菜单 UI 接线仍待完成。

## GitHub Actions（仓库根目录）

将本包内容展开到仓库根目录。`.github/workflows/unity-ci.yml` 必须实际在仓库顶层；只上传 ZIP 不会替换 main 的旧 workflow。推送新提交后在 Actions 页面手动选目标平台运行。

1. 在 Unity Hub 登录，Preferences → Licenses → Add → Get a free personal license。已有 Personal 也按官方流程补一个并定位 `Unity_lic.ulf`。不需要本机安装完整 Editor 才能配 Secret。
2. 在 GitHub 仓库 Settings → Secrets and variables → Actions 添加 `UNITY_LICENSE`（完整 ULF XML 文本）、`UNITY_EMAIL`、`UNITY_PASSWORD`。不要把这三个值发到聊天、提交或上传。
3. 推送后运行 **verify**。缺少任一 secret 会在第一步明确报错，不会调用旧激活 Action，也不会假装成功。前四步不再存在 `game-ci/unity-request-activation-file@v2`。
4. workflow 自动选根目录、`StrikeZeroUnity/` 或仓库根的 `StrikeZeroUnity_CI_Source.zip`。ZIP 必须直接包含 Assets、Packages、ProjectSettings，不可是多套一层目录。会检查版本、仓库目录安全、真实测试报告、非空两张 PNG、Player 关键文件。
5. `manual-activation-diagnostic` 必须手动把 `request_alf` 设为 true。它只针对私有仓库与支持手动授权的非 Personal 许可，产物保留一天，不能用作跑通构建或替代 Personal。普通授权以 GameCI / Unity 官方说明为准：https://game.ci/docs/github/activation/

动作输入按 `game-ci/unity-builder@v4` 与 `unity-test-runner@v4` 的 action.yml 核对；runner 使用 `ubuntu-24.04`，不降 Unity 版本。Docker Hub 清单在本机超时，未核到 tag 是否存在，也没从本机向 GitHub 提交或重跑，因此**云端成功状态未验证**。

## 本地真实验证

本机已用官方 6000.0.85f2 的隔离副本（revision b028303d8e7d）完成：

- 首次导入编译发现 manifest 缺少 `com.unity.modules.audio` 与 `com.unity.modules.animation`，已补；这是原工程未到过的阶段。
- 第二次与最终 EditMode：4/4 Passed、0 Failed、0 Skipped，四份独立测试记录。运行器 XML 见 `TestArtifacts/EditModeResults.xml`。首次导入期间不要加 `-quit` 或用 `-runTests -quit`；由 Test Framework 管理退出。
- `BatchBuildAndCapture` 实际在 D3D11 图上生成两张 1280×720 PNG，再产出 Windows Player。修正了 glTFast 的 `baseColorTexture` / `baseColorFactor` 被错误按 URP 属性读取导致贴图丢失；也调低了原先过曝的灯光与自发光。
- 本机 Unicode 工作目录触发 Burst 临时文件权限问题；用 ASCII junction 与可写 TEMP 做验证，最终本机 Player 构建还关闭了 Burst AOT（运行环境问题，不写入 CI）。构建日志 `Build Finished, Result: Success.`、退出码 0。没有独立启动 Player 的证据，也没有完整战斗通关或 60 FPS 证据。
- 两张截图只用于验证模型可见、主机和两个预览敌人同框、两图不同和不是纯色；构图、色彩与细部美术仍需复核。截图在 `Builds/VerifyShots/`，本地验证后可从 ZIP 外单独查看。

直接复现（路径按你的 ASCII 工作目录替换）：

```powershell
$Unity = 'D:\unity6000\Editor\Unity.exe'
$Project = 'D:\szbuild'
& $Unity -batchmode -projectPath $Project -runTests -testPlatform editmode -testResults "$Project\TestArtifacts\EditModeResults.xml" -logFile "$Project\TestArtifacts\unity-test.log"
& $Unity -batchmode -projectPath $Project -executeMethod StrikeZero.Editor.StrikeZeroAutoBuilder.BatchBuildAndCapture -buildTarget StandaloneWindows64 -force-d3d11 -logFile "$Project\TestArtifacts\unity-build.log" -quit
python "$Project\ci\check.py" tests "$Project\TestArtifacts" "$Project"
python "$Project\ci\check.py" outputs "$Project\Builds" StandaloneWindows64
```

## 仍未关闭

见移交包 `01_优化目录.md`：UI/运行时脚本同名文件拆分、完整正常通关、VRM/模型动作与其余 Boss、完整背包预览、触控及 WebGL2 P1 未在本轮宣称完成。当前测试四条是核心数值单测，不等于游戏整体可用。
