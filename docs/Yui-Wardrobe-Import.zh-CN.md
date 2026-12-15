# Yui Wardrobe 增量导入工具

本分支从 Desktop Locomotion Fix v1.0.0 的 main 建立，只新增通用 Unity Editor 导入窗口。
不包含 Lazuli、Lilyte、LisetteBob 等第三方商业资产、个人 Prefab、生成的材质或控制器。
现有 Yui Wardrobe v2.1.1 / Native Face v2.2.0 已配置的工程是本工具的前提；本分支不是从空工程重建整个 Avatar 的安装包。

## 安装
在现有工程中将 Assets/YuiWardrobe/Editor/YuiWardrobeImportWindow.cs 复制至同一路径（UTF-8）。
保留现有 Builder 和 Native Face 脚本与生成资源。Unity 自动生成脚本 meta。不要覆盖项目 Assets 目录。
打开个人 Lazuli_Yui_Custom.prefab（Prefab Mode），执行 Tools > Yui Wardrobe > 7. Import clothing or accessories。

## 衣装
导入作者 UnityPackage 及依赖。优先选 Lazuli 适配版。跨素体先 MochiFitter，必要时 MA Setup Outfit；确认材质、蒙皮及 PhysBone。
窗口支持选 Project Prefab 根节点（实例化到 Avatar 下），或者已适配且位于个人 Avatar 根节点下的场景对象。
选择 Outfit，填写中文名称、可选菜单图标。可选添加 Body_Base 的穿着形态；只填写作者明确要求且不会与鞋袜等现有规则冲突的参数。
点击导入。共用 Yui_Wardrobe_Outfit Int 参数，保留 0/1/2 和已注册值，新值从 10–255 的空位分配。新衣装默认关闭，MA 对象开关提供明确的开/关状态。
衣装选项由 MA 子菜单生成，超出单页容量由 MA 自动分页（https://modular-avatar.nadena.dev/docs/reference/menu-item）。
不要再次运行旧版第 1 项生成器：它会重建衣柜，无法完整保留此工具的新增分类、形态及饰品。

## 饰品
选 Accessory，填写名称及分类，选择默认显示与否；眼镜、帽子、发夹、手持道具等可独立开关。
刚性 Prefab 可选择人形骨骼挂载，例如 Head、LeftHand、RightHand；工具不会自动校准位置/旋转/缩放，须预览调整。
蒙皮饰品必须先正确适配，不用刚性挂载。资源自带 MA 菜单、形态、PhysBone 保留，可能需要解决重复控制。
饰品使用独立命名的自动同步参数，重建游戏菜单时保持同一个已生成控制节点即可保存参数身份。
导入操作可以 Undo；Ctrl+S 保存个人 Prefab；Build & Test 观察穿模、骨骼、菜单和参数预算。
新发型可作为独立饰品添加，但本版不会自动生成与原有三种发型互斥的选择或头皮形态规则。

## 正式发布
VCC 备份整个工程（保留 Assets、Packages、ProjectSettings 和 meta）。
普通场景只保留一个活动的个人 Avatar。VRChat SDK > Show Control Panel > Builder > Build & Publish Your Avatar Online，Windows、Private。
首次上传需要 New User 或更高信任等级、合规资产使用权；上传后保留 Pipeline Manager Blueprint ID，后续用同一 ID 更新。
官方文档：https://creators.vrchat.com/avatars/creating-your-first-avatar/

## 测试边界
基于现有 v2.1.1 Builder 的 MA API 用法和用户实际通过的 v2.2.0 面捕基线。
源码检查：不重建衣柜，不直接修改 Descriptor、Animator 或 Expression Parameters 资产；独立 Undo 分组；MA 目标回读检查。
未在 Unity 中编译/运行该新增窗口；不宣称实际新增衣物适配、MA 构建、远端同步或 aislop 已通过。
