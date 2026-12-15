// Additive wardrobe editor for an already configured Lazuli personal prefab.
// No vendor assets, runtime components or face/locomotion controller edits.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using nadena.dev.modular_avatar.core;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using Object = UnityEngine.Object;

namespace YuiWardrobe
{
    public sealed class WardrobeImportWindow : EditorWindow
    {
        const string AvatarPath = "Assets/Elychiffon/Avatar/Lazuli/Pre/Lazuli_Yui_Custom.prefab";
        const string OutfitParam = "Yui_Wardrobe_Outfit";
        const string UndoName = "Yui Wardrobe import";
        enum Kind { Outfit, Accessory }
        [Serializable] sealed class Fit { public int index; public float weight; }
        [SerializeField] GameObject source;
        [SerializeField] Kind kind;
        [SerializeField] string label = "";
        [SerializeField] string category = "新增饰品";
        [SerializeField] bool defaultOn, attachToBone;
        [SerializeField] HumanBodyBones bone = HumanBodyBones.Head;
        [SerializeField] Texture2D icon;
        [SerializeField] List<Fit> fit = new List<Fit>();
        Vector2 scroll;

        [MenuItem("Tools/Yui Wardrobe/7. Import clothing or accessories")]
        static void Open()
        {
            var w = GetWindow<WardrobeImportWindow>("Yui 衣柜导入");
            w.minSize = new Vector2(410, 460);
            if (Selection.activeGameObject) w.source = Selection.activeGameObject;
            w.Show();
        }

        static GameObject Avatar()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            return stage != null && stage.assetPath == AvatarPath ? stage.prefabContentsRoot : null;
        }

        void OnGUI()
        {
            var root = Avatar();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("增量导入 · 不重建衣柜或面捕", EditorStyles.boldLabel);
            if (!root)
            {
                EditorGUILayout.HelpBox("请在 Project 中双击 Lazuli_Yui_Custom.prefab 进入 Prefab Mode。", MessageType.Info);
                if (GUILayout.Button("打开个人 Prefab"))
                {
                    var p = AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPath);
                    if (p) AssetDatabase.OpenAsset(p);
                    else Debug.LogError("Missing " + AvatarPath);
                }
            }
            EditorGUI.BeginChangeCheck();
            source = (GameObject)EditorGUILayout.ObjectField("Prefab / 已摆放对象", source, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck() && source) label = source.name;
            kind = (Kind)EditorGUILayout.EnumPopup("类型（Outfit / Accessory）", kind);
            label = EditorGUILayout.TextField("游戏内名称", label);
            icon = (Texture2D)EditorGUILayout.ObjectField("菜单图标（可选）", icon, typeof(Texture2D), false);
            if (kind == Kind.Accessory)
            {
                category = EditorGUILayout.TextField("饰品分类", category);
                defaultOn = EditorGUILayout.Toggle("默认显示", defaultOn);
                if (source && EditorUtility.IsPersistent(source))
                {
                    attachToBone = EditorGUILayout.Toggle("刚性饰品挂载骨骼", attachToBone);
                    if (attachToBone) bone = (HumanBodyBones)EditorGUILayout.EnumPopup("挂载骨骼", bone);
                }
            }
            else EditorGUILayout.HelpBox("衣装与当前 Lilyte、原作礼服共用互斥参数。新衣装默认不显示。", MessageType.Info);

            var body = root ? Body(root) : null;
            if (kind == Kind.Outfit && body && body.sharedMesh)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("穿着时素体形态（可选）", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("仅设置该衣装明确需要的形态。不要重复控制现有鞋袜 Heel 等参数；相同形态的多重控制须实机验证。", MessageType.Info);
                var names = Enumerable.Range(0, body.sharedMesh.blendShapeCount).Select(body.sharedMesh.GetBlendShapeName).ToArray();
                if (names.Length > 0)
                {
                    for (int i = 0; i < fit.Count; i++)
                    {
                        EditorGUILayout.BeginHorizontal();
                        fit[i].index = EditorGUILayout.Popup(Mathf.Clamp(fit[i].index, 0, names.Length - 1), names);
                        fit[i].weight = EditorGUILayout.Slider(fit[i].weight, 0, 100);
                        bool remove = GUILayout.Button("−", GUILayout.Width(28));
                        EditorGUILayout.EndHorizontal();
                        if (remove) { fit.RemoveAt(i); i--; }
                    }
                    if (GUILayout.Button("添加形态")) fit.Add(new Fit());
                }
            }
            if (source)
            {
                int meshes = source.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
                int merges = source.GetComponentsInChildren<ModularAvatarMergeArmature>(true).Length;
                EditorGUILayout.HelpBox("Skinned meshes: " + meshes + " / MA Merge Armature: " + merges +
                    "\n未适配衣物请先使用 MochiFitter 或 MA Setup Outfit；本工具不自动重绑蒙皮。", MessageType.None);
                if (source.GetComponentsInChildren<ModularAvatarMenuInstaller>(true).Length > 0)
                    EditorGUILayout.HelpBox("资源自带菜单安装器；会保留。请检查是否与新增开关同时控制同一对象。", MessageType.Warning);
                if (source.GetComponentsInChildren<ModularAvatarShapeChanger>(true).Length > 0)
                    EditorGUILayout.HelpBox("资源自带 Shape Changer；请检查是否为可逆形态。", MessageType.Warning);
            }
            using (new EditorGUI.DisabledScope(!root || !source || EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("导入并创建游戏内菜单", GUILayout.Height(35)))
                    try { Import(root); }
                    catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("Yui 衣柜", ex.Message, "OK"); }
            EditorGUILayout.HelpBox("导入后可在 Scene 调整位置与穿模。Ctrl+S 保存个人 Prefab，再 Build & Test。无需执行旧版 1、4、6 号生成命令。", MessageType.Info);
            EditorGUILayout.EndScrollView();
        }

        static SkinnedMeshRenderer Body(GameObject root)
        {
            var t = root.transform.Find("Body_Base");
            return t ? t.GetComponent<SkinnedMeshRenderer>() : null;
        }

        static string ValidName(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || name.Contains("/")) throw new InvalidOperationException("名称不能为空或包含 /。");
            return name;
        }

        static string UniqueName(Transform parent, string name)
        {
            string candidate = name;
            for (int i = 2; parent.Find(candidate); i++) candidate = name + " (" + i + ")";
            return candidate;
        }

        static Transform Node(Transform parent, string name)
        {
            var g = new GameObject(UniqueName(parent, name));
            Undo.RegisterCreatedObjectUndo(g, UndoName);
            Undo.SetTransformParent(g.transform, parent, UndoName);
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            g.transform.localScale = Vector3.one;
            return g.transform;
        }

        static ModularAvatarMenuItem Menu(Transform node, string title, VRCExpressionsMenu.Control.ControlType type, string parameter, int value, bool initial, Texture2D image = null)
        {
            var m = Undo.AddComponent<ModularAvatarMenuItem>(node.gameObject);
            m.Control = new VRCExpressionsMenu.Control {
                type = type, icon = image, value = value,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = parameter },
                subParameters = Array.Empty<VRCExpressionsMenu.Control.Parameter>(),
                labels = Array.Empty<VRCExpressionsMenu.Control.Label>()
            };
            m.label = title; m.automaticValue = false;
            m.isDefault = initial; m.isSaved = true; m.isSynced = true;
            if (type == VRCExpressionsMenu.Control.ControlType.SubMenu) m.MenuSource = SubmenuSource.Children;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Category(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t)
            {
                var m = t.GetComponent<ModularAvatarMenuItem>();
                if (!m || m.Control.type != VRCExpressionsMenu.Control.ControlType.SubMenu || m.MenuSource != SubmenuSource.Children)
                    throw new InvalidOperationException("同名对象不是 MA 子菜单：" + name);
                return t;
            }
            t = Node(parent, name);
            Menu(t, name, VRCExpressionsMenu.Control.ControlType.SubMenu, "", 0, false);
            return t;
        }

        static int NextOutfit(GameObject root)
        {
            var used = new HashSet<int>(root.GetComponentsInChildren<ModularAvatarMenuItem>(true)
                .Where(m => m.Control?.parameter?.name == OutfitParam)
                .Select(m => (int)m.Control.value));
            if (!used.Contains(0) || !used.Contains(1) || !used.Contains(2))
                throw new InvalidOperationException("未找到原有三套衣装菜单；请使用已配置的个人 Prefab。");
            for (int i = 10; i <= 255; i++) if (!used.Contains(i)) return i;
            throw new InvalidOperationException("衣装 Int 参数已经用完 10–255。");
        }

        static void Toggle(Transform item, GameObject target, bool invert, bool active)
        {
            var c = Undo.AddComponent<ModularAvatarObjectToggle>(item.gameObject);
            c.Inverted = invert;
            c.Objects = new List<ToggledObject> { new ToggledObject {
                Object = new AvatarObjectReference(target), Active = active } };
            EditorUtility.SetDirty(c);
            if (c.Objects[0].Object.Get(c) != target)
                throw new InvalidOperationException("MA 目标引用无法回读：" + target.name);
        }

        static bool Registered(GameObject root, GameObject target)
        {
            return root.GetComponentsInChildren<ModularAvatarObjectToggle>(true)
                .Any(c => c.Objects != null && c.Objects.Any(o => o.Object.Get(c) == target));
        }

        static void CheckPath(Transform t, Transform root)
        {
            while (t != root)
            {
                if (!t || !t.parent) throw new InvalidOperationException("目标不在 Avatar 内。");
                if (t.CompareTag("EditorOnly")) throw new InvalidOperationException("EditorOnly 会在构建时删除对象：" + t.name);
                if (t.parent.Cast<Transform>().Count(x => x.name == t.name) != 1)
                    throw new InvalidOperationException("存在同名兄弟对象，请先改名：" + t.name);
                t = t.parent;
            }
        }

        void Import(GameObject root)
        {
            var title = ValidName(string.IsNullOrWhiteSpace(label) ? source.name : label);
            var wardrobe = root.transform.Find("衣柜");
            var page = wardrobe ? wardrobe.Find(kind == Kind.Outfit ? "衣装" : "发饰") : null;
            if (!page || !root.GetComponent<VRCAvatarDescriptor>())
                throw new InvalidOperationException("找不到已配置的个人衣柜。");
            bool asset = EditorUtility.IsPersistent(source);
            bool rigid = asset && kind == Kind.Accessory && attachToBone;
            if (asset && (PrefabUtility.GetPrefabAssetType(source) == PrefabAssetType.NotAPrefab || source.transform.parent))
                throw new InvalidOperationException("请选择 Project 中的 Prefab 根节点。");
            if (!asset)
            {
                if (source.transform.parent != root.transform || source == wardrobe.gameObject ||
                    source.name == "Armature" || source.name == "Dynamics" || source.name == "Body" || source.name == "Body_Base" ||
                    source.GetComponentsInChildren<Renderer>(true).Length == 0)
                    throw new InvalidOperationException("请选择新导入、已适配并直接位于 Avatar 下的衣物或饰品根节点，而非原作骨骼、素体或控制对象。");
                if (Registered(root, source)) throw new InvalidOperationException("此对象已经由衣柜开关控制。");
                CheckPath(source.transform, root.transform);
            }
            if (source.GetComponentInChildren<VRCAvatarDescriptor>(true))
                throw new InvalidOperationException("不能把另一个完整 Avatar 当作衣物导入。");
            if (rigid && (source.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length != 0 ||
                          source.GetComponentsInChildren<ModularAvatarMergeArmature>(true).Length != 0))
                throw new InvalidOperationException("蒙皮衣物/饰品应使用适配骨骼，而不是刚性挂载。");

            Transform parent = root.transform;
            if (rigid)
            {
                var animator = root.GetComponent<Animator>();
                if (!animator || !animator.isHuman || bone == HumanBodyBones.LastBone)
                    throw new InvalidOperationException("请选择有效的人形骨骼。");
                parent = animator.GetBoneTransform(bone);
                if (!parent) throw new InvalidOperationException("Avatar 缺少选定骨骼。");
                CheckPath(parent, root.transform);
            }
            var armature = root.transform.Find("Armature");
            if (source.GetComponentsInChildren<ModularAvatarMergeArmature>(true).Length != 0 && !armature)
                throw new InvalidOperationException("找不到目标 Armature。");
            int value = kind == Kind.Outfit ? NextOutfit(root) : 1;
            string parameter = kind == Kind.Outfit ? OutfitParam : "Yui_Extra_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            bool initial = kind == Kind.Accessory && defaultOn;
            string group = kind == Kind.Accessory ? ValidName(category) : null;
            var body = Body(root);
            var shapes = new List<ChangedShape>();
            if (kind == Kind.Outfit && fit.Count > 0)
            {
                if (!body || !body.sharedMesh) throw new InvalidOperationException("Body_Base 不存在。");
                if (fit.Select(f => f.index).Distinct().Count() != fit.Count)
                    throw new InvalidOperationException("同一形态不能重复设置。");
                foreach (var f in fit)
                {
                    if (f.index < 0 || f.index >= body.sharedMesh.blendShapeCount)
                        throw new InvalidOperationException("形态索引失效。");
                    string name = body.sharedMesh.GetBlendShapeName(f.index);
                    shapes.Add(new ChangedShape { Object = new AvatarObjectReference(body.gameObject), ShapeName = name, ChangeType = ShapeChangeType.Set, Value = f.weight });
                }
            }

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            try
            {
                GameObject target = source;
                if (asset)
                {
                    target = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
                    if (!target) throw new InvalidOperationException("Prefab 实例化失败。");
                    Undo.RegisterCreatedObjectUndo(target, UndoName);
                    target.name = UniqueNameExceptSelf(parent, target.transform, title);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                }
                CheckPath(target.transform, root.transform);
                // Retarget only unresolved or external merge references; preserve explicit
                // intra-avatar targets (e.g. secondary armature merge).
                foreach (var merge in target.GetComponentsInChildren<ModularAvatarMergeArmature>(true))
                {
                    var current = merge.mergeTarget.Get(merge);
                    if (current && (current.transform == root.transform || current.transform.IsChildOf(root.transform)) &&
                        !current.transform.IsChildOf(target.transform) && current != target)
                        continue;
                    if (current && current.transform.IsChildOf(target.transform))
                    {
                        Debug.LogWarning("保留资源内部 Merge Armature 目标，请核对其主骨骼是否已绑定：" + merge.name, merge);
                        continue;
                    }
                    Undo.RecordObject(merge, UndoName);
                    merge.mergeTarget = new AvatarObjectReference(armature.gameObject);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(merge);
                    EditorUtility.SetDirty(merge);
                }
                if (kind == Kind.Accessory) page = Category(page, group);
                if (kind == Kind.Outfit && target.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0 &&
                    target.GetComponentsInChildren<ModularAvatarMergeArmature>(true).Length == 0)
                    Debug.LogWarning("未检测到 MA Merge Armature；如果衣装不是已手工绑定的模型，请先完成适配。", target);
                var item = Node(page, title);
                Menu(item, title, VRCExpressionsMenu.Control.ControlType.Toggle, parameter, value, initial, icon);
                Toggle(item, target, false, true);
                Toggle(item, target, true, false);
                if (shapes.Count != 0)
                {
                    var changer = Undo.AddComponent<ModularAvatarShapeChanger>(item.gameObject);
                    changer.Inverted = false; changer.Shapes = shapes; EditorUtility.SetDirty(changer);
                    if (shapes.Any(s => s.Object.Get(changer) != body.gameObject))
                        throw new InvalidOperationException("素体形态引用回读失败。");
                }
                Undo.RecordObject(target, UndoName);
                target.SetActive(initial);
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                EditorSceneManager.MarkSceneDirty(root.scene);
                Undo.CollapseUndoOperations(undo);
                source = target;
                Selection.activeGameObject = target;
                Debug.Log("[Yui Wardrobe] " + title + " / " + parameter + "=" + value + ". Save personal prefab and Build & Test.", target);
                EditorUtility.DisplayDialog("Yui 衣柜", "已创建菜单和对象开关。\n新对象：" + target.name +
                    "\n衣装参数：" + parameter + " = " + value +
                    "\n若需调整位置，可在 Hierarchy 临时启用对象；调整完成后恢复默认状态。Ctrl+S 保存，再 Build & Test。", "OK");
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
        }

        static string UniqueNameExceptSelf(Transform parent, Transform self, string name)
        {
            string candidate = name;
            for (int i = 2; parent.Cast<Transform>().Any(t => t != self && t.name == candidate); i++)
                candidate = name + " (" + i + ")";
            return candidate;
        }
    }
}
