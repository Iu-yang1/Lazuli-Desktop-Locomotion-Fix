using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace LazuliDesktopLocomotionFix
{
    internal sealed class FixWindow : EditorWindow
    {
        private const string OutputRoot = "Assets/LazuliDesktopLocomotionFixGenerated";
        private const string ManifestName = "restore.json";

        // Movement-only v2.2.x -> v2.0.2 SDK references. Both versions use a vendor-owned idle clip.
        private static readonly Dictionary<string, string> ProxyGuids = new Dictionary<string, string>
        {
            {"3ecbdff424c523e4ca65501edf73e39f", "23dba0ec7d8ff8443bdfe3434c6b3130"},
            {"3f1a4393129083341bc4e165f9fb350a", "b6d456f2ed810364ebe3be917824b2e7"},
            {"6409d194e71bf6446abf06300bf1ffc6", "37dab4a2c63deb643bc9de4da0d212ed"},
            {"070da9e2ec073f84c98465dfce13ac94", "3f5e872b50a268c41a98ee9d299d2153"},
            {"156b40e9e17ea594fad24f9dcb4c5075", "918c44c9b072e6549b41f11912f44876"},
            {"45a2196786d23c744a7e9a83d353d5b6", "e8f272970e172914e8e134af1a1a337e"},
            {"76899d122c48e9746af33fa8ed8aaf7a", "954b4bdbab2834743b2e07d6621629e5"},
            {"749e1664f2c2ee44a9d5c9d8c0057902", "036e18dc9d3a7dd428f7d83bf5c65db4"},
            {"e49fb9f49e734854c8936236392f8832", "95ec853e6c7731048be077df8b455bd0"},
            {"2c84fc67ec2766b4b8ecb6f852693c73", "7f5045c3393abd04083addcb73707c1b"},
            {"e2ea9b84991aa204d84f9ab2fb469b81", "83bb232deb6e1f345abe776aa2ea85ce"},
        };

        private const string StockIdleGuid = "32ea2e8db13d01e46bbf0c8a5d8b3866";

        [Serializable]
        private sealed class RestoreManifest
        {
            public string originalGuid;
            public string generatedGuid;
        }

        private sealed class Plan
        {
            public AnimatorController controller;
            public BlendTree standing;
            public readonly Dictionary<int, AnimationClip> children = new Dictionary<int, AnimationClip>();
            public readonly List<string> lines = new List<string>();
            public int missing;
            public int Count => children.Count;
        }

        private VRCAvatarDescriptor avatar;
        private string report = "";
        private Vector2 scroll;
        private bool chinese = true;

        [MenuItem("Tools/Lazuli/Desktop Locomotion Fix")]
        private static void Open()
        {
            var window = GetWindow<FixWindow>("Lazuli Locomotion");
            if (Selection.activeGameObject != null)
                window.avatar = Selection.activeGameObject.GetComponentInParent<VRCAvatarDescriptor>(true);
            window.minSize = new Vector2(420, 320);
        }

        private string T(string zh, string en) => chinese ? zh : en;

        private void OnGUI()
        {
            chinese = EditorGUILayout.ToggleLeft("中文 / Chinese", chinese);
            EditorGUILayout.LabelField("Lazuli Desktop Locomotion Fix", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(T("仅修复 Base 层已知的站立移动回归。不会修改 FX、面捕或原厂资源。请在 Hierarchy 中选择 Avatar。",
                "Repairs only the known standing locomotion regression in Base. Select an avatar in the Hierarchy; original assets and face tracking are preserved."), MessageType.Info);
            avatar = (VRCAvatarDescriptor)EditorGUILayout.ObjectField(T("目标 Avatar", "Avatar"), avatar, typeof(VRCAvatarDescriptor), true);
            if (GUILayout.Button(T("使用 Hierarchy 当前选择", "Use Hierarchy selection")))
                avatar = Selection.activeGameObject == null ? null : Selection.activeGameObject.GetComponentInParent<VRCAvatarDescriptor>(true);

            using (new EditorGUI.DisabledScope(avatar == null || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button(T("分析（只读）", "Analyze (read-only)"))) Execute(() =>
                {
                    var plan = Analyze(GetBase(avatar, out _));
                    report = Format(plan);
                });
                if (GUILayout.Button(T("生成并应用修复", "Generate and apply fix"))) Execute(Apply);
                if (GUILayout.Button(T("恢复应用前的 Base", "Restore original Base"))) Execute(Restore);
            }
            if (GUILayout.Button(T("复制报告", "Copy report"))) EditorGUIUtility.systemCopyBuffer = report;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.TextArea(report, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        private void Execute(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                report += "\nERROR: " + ex.Message;
                Debug.LogException(ex);
            }
        }

        private static AnimatorController GetBase(VRCAvatarDescriptor target, out int index)
        {
            if (target == null || EditorUtility.IsPersistent(target) || !target.gameObject.scene.IsValid())
                throw new InvalidOperationException("Select a scene avatar or open the prefab in Prefab Mode.");
            if (!target.customizeAnimationLayers)
                throw new InvalidOperationException("This avatar uses default playable layers; no Lazuli fix is required.");
            var layers = target.baseAnimationLayers;
            index = Array.FindIndex(layers, layer => layer.type == VRCAvatarDescriptor.AnimLayerType.Base);
            if (index < 0 || layers[index].isDefault || !(layers[index].animatorController is AnimatorController controller))
                throw new InvalidOperationException("No custom AnimatorController is assigned to Base.");
            return controller;
        }

        private static IEnumerable<AnimatorState> States(AnimatorController controller)
        {
            var seen = new HashSet<AnimatorStateMachine>();
            foreach (var layer in controller.layers)
                foreach (var state in States(layer.stateMachine, seen))
                    yield return state;
        }

        private static IEnumerable<AnimatorState> States(AnimatorStateMachine machine, HashSet<AnimatorStateMachine> seen)
        {
            if (machine == null || !seen.Add(machine)) yield break;
            foreach (var child in machine.states) yield return child.state;
            foreach (var nested in machine.stateMachines)
                foreach (var state in States(nested.stateMachine, seen))
                    yield return state;
        }

        private static AnimatorState State(AnimatorController controller, string name)
        {
            return States(controller).Where(s => s != null && s.name == name).Distinct().SingleOrDefault();
        }

        private static string GuidOf(UnityEngine.Object asset)
        {
            return asset != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long _)
                ? guid : "";
        }

        private static AnimationClip Replacement(Motion motion, Plan plan, string location)
        {
            if (motion is AnimationClip idle && GuidOf(idle) == StockIdleGuid)
            {
                plan.lines.Add(location + ": preserved vendor idle (" + idle.name + ")");
                return null;
            }
            if (!(motion is AnimationClip clip) || !ProxyGuids.TryGetValue(GuidOf(clip), out var guid))
            {
                plan.lines.Add(location + ": unchanged (" + (motion != null ? motion.name : "missing motion") + ")");
                if (motion == null) plan.missing++;
                return null;
            }
            if (clip.length > 0.001f)
            {
                plan.lines.Add(location + ": unchanged (custom animated clip " + clip.name + ")");
                return null;
            }
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var proxy = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (proxy == null || !proxy.name.StartsWith("proxy_", StringComparison.Ordinal))
            {
                plan.missing++;
                plan.lines.Add(location + ": unresolved SDK proxy GUID " + guid);
                return null;
            }
            plan.lines.Add(location + ": " + clip.name + " -> " + proxy.name);
            return proxy;
        }

        private static Plan Analyze(AnimatorController controller)
        {
            if (AssetDatabase.GetAssetPath(controller).StartsWith(OutputRoot + "/", StringComparison.Ordinal))
                throw new InvalidOperationException("This Base is already generated. Restore it before applying again.");
            var plan = new Plan { controller = controller };
            var standing = State(controller, "Standing");
            var restore = State(controller, "RestoreTracking");
            plan.standing = standing != null ? standing.motion as BlendTree : null;
            if (plan.standing == null || plan.standing.name != "Lazuli_StandingLocomotion" ||
                !AssetDatabase.IsMainAsset(plan.standing))
                throw new InvalidOperationException("Expected the standalone Lazuli_StandingLocomotion BlendTree.");
            if (restore == null)
                throw new InvalidOperationException("Expected the Lazuli RestoreTracking state.");
            var children = plan.standing.children;
            for (int i = 0; i < children.Length; i++)
            {
                var clip = Replacement(children[i].motion, plan, "Standing[" + i + "]");
                if (clip != null) plan.children.Add(i, clip);
            }
            plan.lines.Add("RestoreTracking: preserved (" + (restore.motion != null ? restore.motion.name : "no motion") + ")");
            return plan;
        }

        private static string Format(Plan plan)
        {
            return "Base: " + AssetDatabase.GetAssetPath(plan.controller) +
                "\nStanding replacements: " + plan.children.Count +
                "\nRestoreTracking replacement: 0 (preserved)" +
                "\nUnresolved motions: " + plan.missing + "\n\n" + string.Join("\n", plan.lines);
        }

        private static void Assign(VRCAvatarDescriptor target, int index, AnimatorController controller)
        {
            Undo.RecordObject(target, "Lazuli Base Locomotion");
            var layers = target.baseAnimationLayers;
            var layer = layers[index];
            layer.animatorController = controller;
            layers[index] = layer;
            target.baseAnimationLayers = layers;
            EditorUtility.SetDirty(target);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
        }

        private void Apply()
        {
            var original = GetBase(avatar, out int index);
            var plan = Analyze(original);
            report = Format(plan);
            if (plan.missing != 0)
                throw new InvalidOperationException("Required motions are unresolved. Install/repair the VRChat Avatars SDK and analyze again.");
            if (plan.Count == 0)
            {
                report += "\nNo known static references to replace; no changes made.";
                return;
            }
            if (!AssetDatabase.IsValidFolder(OutputRoot))
                AssetDatabase.CreateFolder("Assets", "LazuliDesktopLocomotionFixGenerated");
            var folderGuid = AssetDatabase.CreateFolder(OutputRoot, "Fix_" + Guid.NewGuid().ToString("N"));
            var folder = AssetDatabase.GUIDToAssetPath(folderGuid);
            if (string.IsNullOrEmpty(folder)) throw new IOException("Cannot create output folder.");
            var controllerPath = folder + "/DesktopLocomotion.controller";
            var treePath = folder + "/Lazuli_StandingLocomotion.asset";
            AnimatorController copy = null;
            try
            {
                if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), controllerPath) ||
                    !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(plan.standing), treePath))
                    throw new IOException("Cannot copy source assets.");
                copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                var tree = AssetDatabase.LoadAssetAtPath<BlendTree>(treePath);
                if (copy == null || tree == null) throw new IOException("Cannot load generated assets.");
                var standing = State(copy, "Standing");
                var restore = State(copy, "RestoreTracking");
                if (standing == null || restore == null ||
                    AssetDatabase.GetAssetPath(standing) != controllerPath ||
                    AssetDatabase.GetAssetPath(restore) != controllerPath ||
                    standing.motion != plan.standing ||
                    restore.motion != State(original, "RestoreTracking").motion)
                    throw new InvalidOperationException("Copied controller does not preserve independent state references.");
                var children = tree.children;
                foreach (var entry in plan.children)
                {
                    var child = children[entry.Key];
                    child.motion = entry.Value;
                    children[entry.Key] = child;
                }
                tree.children = children;
                standing.motion = tree;
                EditorUtility.SetDirty(tree);
                EditorUtility.SetDirty(standing);
                EditorUtility.SetDirty(copy);
                AssetDatabase.SaveAssetIfDirty(tree);
                AssetDatabase.SaveAssetIfDirty(copy);
                var manifest = new RestoreManifest { originalGuid = GuidOf(original), generatedGuid = GuidOf(copy) };
                File.WriteAllText(folder + "/" + ManifestName, JsonUtility.ToJson(manifest, true));
                AssetDatabase.ImportAsset(folder + "/" + ManifestName, ImportAssetOptions.ForceSynchronousImport);
                Assign(avatar, index, copy);
                report += "\nApplied " + plan.Count + " references.\nGenerated: " + controllerPath +
                    "\nSave the scene/prefab. Original assets remain unchanged.";
            }
            catch
            {
                // Never delete an asset that was already assigned to the avatar.
                if (copy == null || avatar.baseAnimationLayers[index].animatorController != copy)
                    AssetDatabase.DeleteAsset(folder);
                throw;
            }
        }

        private void Restore()
        {
            var current = GetBase(avatar, out int index);
            var path = AssetDatabase.GetAssetPath(current);
            if (!path.StartsWith(OutputRoot + "/", StringComparison.Ordinal))
                throw new InvalidOperationException("Current Base is not a generated controller.");
            var folder = Path.GetDirectoryName(path).Replace('\\', '/');
            var manifestAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "/" + ManifestName);
            if (manifestAsset == null) throw new IOException("Restore manifest is missing.");
            var manifest = JsonUtility.FromJson<RestoreManifest>(manifestAsset.text);
            if (manifest == null || manifest.generatedGuid != GuidOf(current))
                throw new InvalidOperationException("Restore manifest does not match current Base.");
            var original = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(manifest.originalGuid));
            if (original == null) throw new IOException("Original Base controller is missing.");
            Assign(avatar, index, original);
            report = "Restored: " + AssetDatabase.GetAssetPath(original) +
                "\nSave the scene/prefab. Generated assets are retained so Undo and other avatars remain valid.";
        }
    }
}
