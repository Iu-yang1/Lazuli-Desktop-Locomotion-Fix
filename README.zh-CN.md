# Lazuli 桌面移动修复工具

针对 Lazuli 2.2.x 键盘移动时站立滑行的已知资源差异，恢复 2.0.2 的 SDK 代理动画引用。不覆盖原厂资源，不修改面捕、FX、表情、衣装或追踪设置。

## 安装与使用

1. 在 VCC 中打开 Unity 2022.3.22f1 的 Avatar 工程，备份项目。
2. 下载仓库 ZIP，将其中的 Assets/LazuliDesktopLocomotionFix 文件夹复制到项目 Assets；也可导入 Actions 构建产物中的 unitypackage。
3. 在 Hierarchy 中选中 Avatar 根节点（场景或 Prefab Mode）。
4. 打开 Tools > Lazuli > Desktop Locomotion Fix，点击分析。原厂 2.2.x 预期 17 个 Standing 移动节点替换、0 个 RestoreTracking 替换和 0 个未解析引用。
5. 点击生成并应用修复，保存场景或 Prefab。恢复时点击恢复应用前的 Base。

只生成独立 Base Controller 与 Standing Blend Tree 副本，位置为 Assets/LazuliDesktopLocomotionFixGenerated。恢复使用原 Controller GUID，不会删除生成资源。保持 Lower Body、FX、Gesture、Action 和原生面捕配置。

旧版 f8b11175… 属于原厂 Lazuli_Stand_Still.anim，而非 SDK Proxy。新版待机与 RestoreTracking 均保留，不需要导入旧版素材。蹲伏、匍匐和落地并非已确认的版本回归，本工具不修改。若 SDK 中没有对应 proxy GUID，请检查 SDK 安装；不要随意复制商业模型资源到仓库。Unity 编译与 VRChat 实机效果尚未验证。

本工具与模型作者、VRChat 无隶属关系；MIT 仅覆盖工具代码。原模型请通过 [官方 BOOTH](https://elychiffon.booth.pm/items/5255692) 获取。
