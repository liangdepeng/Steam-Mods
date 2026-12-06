using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Rendering;
using UnityEngine;

namespace PreviewBuild {
    public sealed class Mod : KMod.UserMod2 {
        public override void OnLoad(Harmony harmony) {
            try {
                Native.Verify();
                harmony.PatchAll(typeof(Mod).Assembly);
                UnityEngine.Debug.Log("[PreviewBuild] 0.1.8 placement preview ready.");
            } catch (Exception error) {
                harmony.UnpatchAll(harmony.Id);
                UnityEngine.Debug.LogError("[PreviewBuild] Could not enable preview: " + error);
            }
        }
    }

    internal static class Native {
        internal static readonly AccessTools.FieldRef<InterfaceTool, bool> Focused = AccessTools.FieldRefAccess<InterfaceTool, bool>("hasFocus");
        internal static readonly Func<DragTool, Vector3, WorldContainer, Vector3> Clamp = AccessTools.MethodDelegate<Func<DragTool, Vector3, WorldContainer, Vector3>>(AccessTools.Method(typeof(DragTool), "ClampPositionToWorld"));
        internal static readonly AccessTools.FieldRef<BuildTool, BuildingDef> Def = AccessTools.FieldRefAccess<BuildTool, BuildingDef>("def");
        internal static readonly AccessTools.FieldRef<BuildTool, IList<Tag>> Materials = AccessTools.FieldRefAccess<BuildTool, IList<Tag>>("selectedElements");
        internal static readonly AccessTools.FieldRef<BuildTool, string> Facade = AccessTools.FieldRefAccess<BuildTool, string>("facadeID");
        internal static readonly AccessTools.FieldRef<InterfaceTool, GameObject> Ghost = AccessTools.FieldRefAccess<InterfaceTool, GameObject>("visualizer");
        internal static readonly AccessTools.FieldRef<BuildTool, int> LastDrag = AccessTools.FieldRefAccess<BuildTool, int>("lastDragCell");
        internal static readonly AccessTools.FieldRef<BuildTool, int> PlacementCount = AccessTools.FieldRefAccess<BuildTool, int>("buildingCount");
        internal static readonly System.Action<BuildTool, int> Place = AccessTools.MethodDelegate<System.Action<BuildTool, int>>(AccessTools.Method(typeof(BuildTool), "TryBuild"));
        internal static readonly System.Action<BuildTool, Vector3> MoveGhost = AccessTools.MethodDelegate<System.Action<BuildTool, Vector3>>(AccessTools.Method(typeof(BuildTool), "UpdateVis"));
        internal static readonly Func<PlayerController, Vector3> Cursor = AccessTools.MethodDelegate<Func<PlayerController, Vector3>>(AccessTools.Method(typeof(PlayerController), "GetCursorPos", Type.EmptyTypes));
        internal static readonly KAnimHashedString[][] EndCaps = {
            GetEndCaps("leftSymbols"), GetEndCaps("rightSymbols"), GetEndCaps("topSymbols"), GetEndCaps("bottomSymbols")
        };

        private static KAnimHashedString[] GetEndCaps(string field) {
            return (KAnimHashedString[])AccessTools.Field(typeof(AnimTileable), field).GetValue(null);
        }

        static Native() {}
        internal static void Verify() {}
    }

    [HarmonyPatch(typeof(BuildTool), "OnActivateTool")]
    internal static class Activate {
        static void Prefix(BuildTool __instance) {
            var control = __instance.GetComponent<PreviewController>();
            if (control) control.Cancel();
        }
        static void Postfix(BuildTool __instance) {
            if (!__instance.GetComponent<PreviewController>()) __instance.gameObject.AddComponent<PreviewController>();
        }
    }
    [HarmonyPatch(typeof(BuildTool), "OnLeftClickDown")]
    internal static class Down {
        static bool Prefix(BuildTool __instance, Vector3 __0) {
            var control = __instance.GetComponent<PreviewController>();
            return !control || !control.Begin(__0);
        }
    }
    [HarmonyPatch(typeof(BuildTool), "OnLeftClickUp")]
    internal static class Up {
        static bool Prefix(BuildTool __instance, Vector3 __0) {
            var control = __instance.GetComponent<PreviewController>();
            return !control || !control.Finish(__0);
        }
    }
    [HarmonyPatch(typeof(BuildTool), "OnDeactivateTool")]
    internal static class Deactivate {
        static void Prefix(BuildTool __instance) {
            var control = __instance.GetComponent<PreviewController>();
            if (control) control.Cancel();
        }
    }
    [HarmonyPatch(typeof(DragTool), "OnFocus")]
    internal static class Focus {
        static void Prefix(DragTool __instance, bool __0) {
            if (!__0 && __instance is BuildTool) {
                var control = __instance.GetComponent<PreviewController>();
                if (control) control.Cancel();
            }
        }
    }
    [HarmonyPatch(typeof(DragTool), "CancelDragging")]
    internal static class CancelDrag {
        static void Prefix(DragTool __instance) {
            if (__instance is BuildTool) {
                var control = __instance.GetComponent<PreviewController>();
                if (control) control.Cancel();
            }
        }
    }
    [HarmonyPatch(typeof(BuildTool), "UpdateVis")]
    internal static class GhostPreview {
        static void Prefix(BuildTool __instance, ref Vector3 __0) {
            var control = __instance.GetComponent<PreviewController>();
            if (control) __0 = control.GhostPosition(__0);
        }
    }
    [HarmonyPatch(typeof(BuildTool), "TryBuild")]
    internal static class PreventEarlyPlacement {
        static bool Prefix(BuildTool __instance) {
            var control = __instance.GetComponent<PreviewController>();
            return !control || !control.Capturing;
        }
    }

    [HarmonyPatch(typeof(BuildTool), "PostProcessBuild")]
    internal static class PlacementSound {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            var original = AccessTools.Method(typeof(GlobalAssets), nameof(GlobalAssets.GetSound), new[] { typeof(string), typeof(bool) });
            var replacement = AccessTools.Method(typeof(PlacementSound), nameof(GetSound));
            int matches = 0;
            foreach (var instruction in instructions) {
                if (!instruction.Calls(original)) {
                    yield return instruction;
                    continue;
                }
                var loadTool = new CodeInstruction(OpCodes.Ldarg_0);
                loadTool.MoveLabelsFrom(instruction);
                loadTool.MoveBlocksFrom(instruction);
                yield return loadTool;
                yield return new CodeInstruction(OpCodes.Ldarg_2);
                yield return new CodeInstruction(OpCodes.Call, replacement);
                matches++;
            }
            if (matches != 1) throw new InvalidOperationException("Could not locate the placement sound in BuildTool.PostProcessBuild.");
        }

        private static string GetSound(string id, bool suppressWarning, BuildTool tool, Vector3 position) {
            var control = tool.GetComponent<PreviewController>();
            return control && control.AlreadyPlayed(position) ? null : GlobalAssets.GetSound(id, suppressWarning);
        }
    }

    // The renderer can see neighboring previews without adding them to the building grid.
    [HarmonyPatch(typeof(BlockTileRenderer), "GetConnectionBits")]
    internal static class TileConnections {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            return UsePreviewTiles(instructions);
        }

        internal static IEnumerable<CodeInstruction> UsePreviewTiles(IEnumerable<CodeInstruction> instructions) {
            var lookup = AccessTools.PropertyGetter(typeof(Grid.ObjectLayerIndexer), "Item");
            var replacement = AccessTools.Method(typeof(ConstructionPreview), nameof(ConstructionPreview.GetRenderTile));
            int matches = 0;
            foreach (var instruction in instructions) {
                if (instruction.Calls(lookup)) {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    matches++;
                }
                yield return instruction;
            }
            if (matches == 0) throw new InvalidOperationException("Could not locate the tile renderer grid lookups.");
        }
    }

    [HarmonyPatch(typeof(BlockTileRenderer), "GetDecorConnectionBits")]
    internal static class TileDecorConnections {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            return TileConnections.UsePreviewTiles(instructions);
        }
    }
}
