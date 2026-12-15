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

        private const string Version = "0.2.0";
        private const string StockIdleGuid = "32ea2e8db13d01e46bbf0c8a5d8b3866";
        private const string CrouchMoveGuid = "1d98b40c4a2fe6d4a957c6ee3f55e457";
        private const string ProneMoveGuid = "292039dd268ee8846a99b5b2ff7670e0";

        // Direction-specific SDK clips. The existing negative playback rate
        // for backward movement, mirroring, and blend coordinates are retained.
        private static readonly string[] CrouchProxies = {
            "3457094102e371c42a1dc43cd659accf", // forward (also reversed for backward)
            "8466eec7b1f616648a737ed487def1f0", // lateral
            "1aa8b70341eb1a548819ab2de0a3dd15", // forward diagonal
            "5ea269fcea5866f46a7acd87566ae0a1", // backward diagonal
        };
        private static readonly string[] ProneProxies = {
            "6c9ee9cc637173d49b2993bca08c631a", // forward (also reversed for backward)
            "116d68f15e1f2f1498404645567c69d6", // lateral
        };
        private static readonly string[] TreeStates = { "Standing", "Crouching", "Prone" };

        private sealed class TreePlan
        {
            public string state;
            public BlendTree tree;
            public readonly Dictionary<int, AnimationClip> children = new Dictionary<int, AnimationClip>();
        }

        [Serializable]
        private sealed class RestoreManifest
        {
            public string originalGuid;
            public string generatedGuid;
        }

        private sealed class Plan
        {
            public AnimatorController controller;
            public readonly List<TreePlan> trees = new List<TreePlan>();
            public readonly List<string> lines = new List<string>();
            public int missing;
            public int Count => trees.Sum(t => t.children.Count);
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
            EditorGUILayout.LabelField("Lazuli Desktop Locomotion Fix v" + Version, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(T("修复站立、蹲姿及匍匐移动。支持直接升级已生成的 Base。不会修改 FX、面捕或原厂资源。",
                "Repairs standing, crouching and prone movement; upgrades previously generated Base controllers. Original assets and face tracking are preserved."), MessageType.Info);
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

        private static string LowPostureProxy(string state, ChildMotion child)
        {
            var guid = GuidOf(child.motion);
            var x = Mathf.Abs(child.position.x);
            var z = child.position.y;
            bool lateral = x > 0.0001f;
            bool longitudinal = Mathf.Abs(z) > 0.0001f;
            if (!lateral && !longitudinal) return null;
            if (state == "Crouching" && guid == CrouchMoveGuid)
                return CrouchProxies[!lateral ? 0 : !longitudinal ? 1 : z > 0 ? 2 : 3];
            if (state == "Prone" && guid == ProneMoveGuid)
                return ProneProxies[lateral && !longitudinal ? 1 : 0];
            return null;
        }

        private static AnimationClip Replacement(ChildMotion child, Plan plan, string state, int index)
        {
            var motion = child.motion;
            var location = state + "[" + index + "]";
            if (motion == null)
            {
                plan.missing++;
                plan.lines.Add(location + ": missing motion");
                return null;
            }
            if (!(motion is AnimationClip clip))
            {
                plan.lines.Add(location + ": unchanged (" + motion.name + ")");
                return null;
            }
            if (child.position.sqrMagnitude < 0.00000001f || GuidOf(clip) == StockIdleGuid)
            {
                plan.lines.Add(location + ": preserved vendor idle (" + clip.name + ")");
                return null;
            }
            string guid;
            if (state == "Standing")
                ProxyGuids.TryGetValue(GuidOf(clip), out guid);
            else
                guid = LowPostureProxy(state, child);
            if (string.IsNullOrEmpty(guid) || clip.length > 0.001f)
            {
                plan.lines.Add(location + ": unchanged (" + clip.name + ")");
                return null;
            }
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var proxy = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (proxy == null || !proxy.name.StartsWith("proxy_", StringComparison.Ordinal))
            {
                plan.missing++;
                plan.lines.Add(location + ": unresolved SDK proxy GUID " + guid);
                return null;
            }
            plan.lines.Add(location + ": " + clip.name + " -> " + proxy.name);
            return proxy;
        }

        private static bool IsGenerated(AnimatorController controller)
        {
            return AssetDatabase.GetAssetPath(controller).StartsWith(OutputRoot + "/", StringComparison.Ordinal);
        }

        private static Plan Analyze(AnimatorController controller)
        {
            var plan = new Plan { controller = controller };
            foreach (var stateName in TreeStates)
            {
                var state = State(controller, stateName);
                var tree = state != null ? state.motion as BlendTree : null;
                if (tree == null || tree.name != "Lazuli_" + stateName + "Locomotion" ||
                    !AssetDatabase.IsMainAsset(tree))
                    throw new InvalidOperationException("Expected standalone Lazuli_" + stateName + "Locomotion BlendTree.");
                var treePlan = new TreePlan { state = stateName, tree = tree };
                var children = tree.children;
                for (int i = 0; i < children.Length; i++)
                {
                    var clip = Replacement(children[i], plan, stateName, i);
                    if (clip != null) treePlan.children.Add(i, clip);
                }
                plan.trees.Add(treePlan);
            }
            var restore = State(controller, "RestoreTracking");
            if (restore == null) throw new InvalidOperationException("Expected the Lazuli RestoreTracking state.");
            plan.lines.Add("RestoreTracking: preserved (" + (restore.motion != null ? restore.motion.name : "no motion") + ")");
            return plan;
        }

        private static string Format(Plan plan)
        {
            return "Tool version: " + Version + "\nBase: " + AssetDatabase.GetAssetPath(plan.controller) +
                "\n" + string.Join("\n", plan.trees.Select(t => t.state + " replacements: " + t.children.Count)) +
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
            var current = GetBase(avatar, out int index);
            var plan = Analyze(current);
            report = Format(plan);
            if (plan.missing != 0)
                throw new InvalidOperationException("Required motions are unresolved. Install/repair the VRChat Avatars SDK and analyze again.");
            if (plan.Count == 0)
            {
                report += IsGenerated(current) ? "\nAlready applied; no changes made." : "\nNo known static references to replace; no changes made.";
                return;
            }
            var original = IsGenerated(current) ? ResolveOriginal(current) : current;
            if (!AssetDatabase.IsValidFolder(OutputRoot))
                AssetDatabase.CreateFolder("Assets", "LazuliDesktopLocomotionFixGenerated");
            var folderGuid = AssetDatabase.CreateFolder(OutputRoot, "Fix_" + Guid.NewGuid().ToString("N"));
            var folder = AssetDatabase.GUIDToAssetPath(folderGuid);
            if (string.IsNullOrEmpty(folder)) throw new IOException("Cannot create output folder.");
            var controllerPath = folder + "/DesktopLocomotion.controller";
            AnimatorController copy = null;
            try
            {
                if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(current), controllerPath))
                    throw new IOException("Cannot copy Base controller.");
                copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (copy == null) throw new IOException("Cannot load generated controller.");
                var restore = State(copy, "RestoreTracking");
                if (restore == null || AssetDatabase.GetAssetPath(restore) != controllerPath ||
                    restore.motion != State(current, "RestoreTracking").motion)
                    throw new InvalidOperationException("Copied controller does not preserve RestoreTracking.");
                foreach (var item in plan.trees)
                {
                    var state = State(copy, item.state);
                    if (state == null || AssetDatabase.GetAssetPath(state) != controllerPath ||
                        state.motion != item.tree)
                        throw new InvalidOperationException("Copied controller does not preserve " + item.state);
                    if (item.children.Count == 0) continue;
                    var treePath = folder + "/Lazuli_" + item.state + "Locomotion.asset";
                    if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(item.tree), treePath))
                        throw new IOException("Cannot copy " + item.state + " tree.");
                    var tree = AssetDatabase.LoadAssetAtPath<BlendTree>(treePath);
                    if (tree == null) throw new IOException("Cannot load " + item.state + " tree.");
                    var children = tree.children;
                    foreach (var entry in item.children)
                    {
                        var child = children[entry.Key];
                        child.motion = entry.Value;
                        children[entry.Key] = child;
                    }
                    tree.children = children;
                    state.motion = tree;
                    EditorUtility.SetDirty(tree);
                    EditorUtility.SetDirty(state);
                    AssetDatabase.SaveAssetIfDirty(tree);
                }
                EditorUtility.SetDirty(copy);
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

        private static AnimatorController ResolveOriginal(AnimatorController current)
        {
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
            if (IsGenerated(original))
                throw new InvalidOperationException("Restore manifest does not refer to the original Base.");
            return original;
        }

        private void Restore()
        {
            var current = GetBase(avatar, out int index);
            var original = ResolveOriginal(current);
            Assign(avatar, index, original);
            report = "Restored: " + AssetDatabase.GetAssetPath(original) +
                "\nSave the scene/prefab. Generated assets are retained so Undo and other avatars remain valid.";
        }
    }
}
