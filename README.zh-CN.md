# Lazuli 桌面移动修复工具 v1.0.0

修复站立、蹲姿、匍匐状态下的键盘滑行。不修改面捕、FX、表情、衣装、原厂资源。

## 安装与升级
1. 从 [正式 Release](https://github.com/Iu-yang1/Lazuli-Desktop-Locomotion-Fix/releases/latest) 下载并导入 unitypackage，或覆盖 Assets/LazuliDesktopLocomotionFix 中的工具源码。
2. 在 Hierarchy 中选中 Avatar 根节点，打开 Tools > Lazuli > Desktop Locomotion Fix，确认版本 v1.0.0。
3. 点击分析：原厂 2.2.x 预期 Standing 17、Crouching 9、Prone 8；已经应用 v0.1.1 的工程预期 0、9、8。未解析数均应为 0。
4. 点击生成并应用修复，保存场景或 Prefab。升级不需要先恢复原厂 Base。
5. 恢复应用前的 Base 将恢复到首次修复前的 Controller；不会删除生成资源。

蹲姿和匍匐的原厂移动动画在三个版本中均为静态姿势。使用 SDK 前进、横移及斜移代理动画，保留原厂待机、RestoreTracking、混合坐标、镜像、播放速率和其他 Playable Layer。2026 年 12 月 15 日，用户在 v0.2.0 中完成站立、蹲姿、匍匐、姿态切换、跳跃落地及摄像头开启时移动共存共 16 项实机测试，全部通过。v1.0.0 仅更新版本、文档及发布流程。面部表情识别和裙摆物理不属于已验收范围。

本工具与模型作者、VRChat 无隶属关系；MIT 仅覆盖工具代码。原模型请通过 [官方 BOOTH](https://elychiffon.booth.pm/items/5255692) 获取。
