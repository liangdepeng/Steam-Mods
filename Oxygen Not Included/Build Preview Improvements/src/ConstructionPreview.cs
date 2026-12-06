using System.Collections.Generic;
using Rendering;
using UnityEngine;

namespace PreviewBuild {
    internal enum Placement {
        Invalid,
        Normal,
        Replacement
    }

    internal sealed class ConstructionPreview {
        private static ConstructionPreview tilePreview;
        private static readonly CellOffset[] Adjacent = {
            new CellOffset(-1, 0), new CellOffset(1, 0), new CellOffset(0, 1), new CellOffset(0, -1)
        };

        private struct CellVisual {
            internal Placement Placement;
            internal KBatchedAnimController Animation;
        }

        private readonly Dictionary<int, CellVisual> visible = new Dictionary<int, CellVisual>();
        private readonly Dictionary<int, Placement> next = new Dictionary<int, Placement>();
        private readonly List<int> previousPath = new List<int>();
        private readonly HashSet<int> sounded = new HashSet<int>();
        private BuildingDef def;
        private BlockTileRenderer tiles;
        private KBatchedAnimController template, cursor;
        private AnimTileable tileable;
        private Tag[] tileableTags;
        private Rotatable rotatable;
        private int layer;
        private string sound;

        internal bool Begin(BuildingDef definition, GameObject visualizer) {
            Reset();
            def = definition;
            layer = LayerMask.NameToLayer("Construction");
            if (def.BlockTileAtlas && def.BlockTilePlaceAtlas) {
                var world = World.Instance;
                if (!world || world.blockTileRenderer == null) return false;
                tiles = world.blockTileRenderer;
                tilePreview = this;
            } else {
                var construction = def.BuildingUnderConstruction;
                if (!construction) return false;
                template = construction.GetComponent<KBatchedAnimController>();
                cursor = visualizer.GetComponent<KBatchedAnimController>();
                if (!template || !cursor || cursor.AnimFiles == null || cursor.AnimFiles.Length == 0 || !cursor.AnimFiles[0]) return false;
                tileable = construction.GetComponent<AnimTileable>();
                if (tileable) {
                    var prefab = construction.GetComponent<KPrefabID>();
                    tileableTags = ResolveConnectionTags(tileable.tags, prefab ? prefab.PrefabTag : Tag.Invalid);
                }
                rotatable = visualizer.GetComponent<Rotatable>();
            }
            sound = GlobalAssets.GetSound("Place_Building_" + def.AudioSize, false);
            return true;
        }

        internal void Update(List<Point> path, List<Placement> placements, BuildTool tool) {
            next.Clear();
            for (int i = 0; i < path.Count; i++) {
                next.Add(Grid.XYToCell(path[i].X, path[i].Y), placements[i]);
            }

            for (int i = previousPath.Count - 1; i >= 0; i--) {
                int cell = previousPath[i];
                var visual = visible[cell];
                bool onPath = next.TryGetValue(cell, out var placement);
                if (placement == visual.Placement) continue;
                Remove(cell, visual);
                visible.Remove(cell);
                if (placement == Placement.Invalid) sounded.Remove(cell);
                if (!onPath && sound != null) PlaySound(tool, cell);
            }

            previousPath.Clear();
            bool canPlay = sound != null && (DebugHandler.InstantBuildMode || Game.Instance.SandboxModeActive ||
                def.MaterialsAvailable(Native.Materials(tool), ClusterManager.Instance.activeWorld));
            for (int i = 0; i < path.Count; i++) {
                var placement = placements[i];
                if (placement == Placement.Invalid) continue;
                int cell = Grid.XYToCell(path[i].X, path[i].Y);
                if (!visible.ContainsKey(cell)) Add(cell, placement);
                previousPath.Add(cell);
                if (canPlay && sounded.Add(cell)) PlaySound(tool, cell);
            }

            if (tileable) {
                foreach (var cell in visible) UpdateEndCaps(cell.Key, cell.Value.Animation);
            }
        }

        private void Add(int cell, Placement placement) {
            var visual = new CellVisual { Placement = placement };
            if (tiles != null) {
                tiles.AddBlock(layer, def, placement == Placement.Replacement, SimHashes.Void, cell, true);
                RefreshTileNeighbors(cell);
            } else {
                var ghost = new GameObject("Preview Build - " + def.PrefabID);
                ghost.SetActive(false);
                ghost.layer = layer;
                ghost.transform.position = Grid.CellToPosCBC(cell, def.SceneLayer);
                var anim = ghost.AddComponent<KBatchedAnimController>();
                anim.sceneLayer = def.SceneLayer;
                anim.fgLayer = template.fgLayer;
                anim.AnimFiles = cursor.AnimFiles;
                anim.materialType = template.materialType;
                anim.initialAnim = template.initialAnim ?? "place";
                anim.initialMode = template.initialMode;
                anim.defaultAnim = template.defaultAnim;
                anim.visibilityType = template.visibilityType;
                ghost.SetActive(true);
                anim.Offset = cursor.Offset;
                anim.Pivot = cursor.Pivot;
                anim.Rotation = cursor.Rotation;
                anim.FlipX = cursor.FlipX;
                anim.FlipY = cursor.FlipY;
                visual.Animation = anim;
            }
            visible.Add(cell, visual);
        }

        private void UpdateEndCaps(int cell, KBatchedAnimController anim) {
            for (int i = 0; i < Adjacent.Length; i++) {
                var offset = rotatable ? rotatable.GetRotatedCellOffset(Adjacent[i]) : Adjacent[i];
                int neighbor = NeighborCell(cell, offset.x, offset.y, Grid.WidthInCells, Grid.HeightInCells);
                bool connected = Grid.IsValidCell(neighbor) &&
                    (visible.ContainsKey(neighbor) || HasTileableNeighbor(neighbor));
                foreach (var symbol in Native.EndCaps[i]) anim.SetSymbolVisiblity(symbol, !connected);
            }
        }

        internal static int NeighborCell(int cell, int dx, int dy, int width, int height) {
            if (width <= 0 || cell < 0) return -1;
            int x = cell % width + dx;
            int y = cell / width + dy;
            return x >= 0 && x < width && y >= 0 && y < height ? y * width + x : -1;
        }

        // A construction prefab can still be inactive, before AnimTileable.OnPrefabInit supplies its default tags.
        internal static Tag[] ResolveConnectionTags(Tag[] tags, Tag prefabTag) {
            if (tags != null && tags.Length > 0) return tags;
            return prefabTag.IsValid ? new[] { prefabTag } : System.Array.Empty<Tag>();
        }

        private bool HasTileableNeighbor(int cell) {
            if (tileableTags == null || tileableTags.Length == 0 || tileable.objectLayer == ObjectLayer.NumLayers) return false;
            var neighbor = Grid.Objects[cell, (int)tileable.objectLayer];
            var prefab = neighbor ? neighbor.GetComponent<KPrefabID>() : null;
            return prefab && prefab.HasAnyTags(tileableTags);
        }

        private void PlaySound(BuildTool tool, int cell) {
            ref int count = ref Native.PlacementCount(tool);
            count = count % 14 + 1;
            var position = Grid.CellToPosCBC(cell, Grid.SceneLayer.Building);
            position.z = 0;
            var audio = SoundEvent.BeginOneShot(sound, position, 1f, false);
            if (def.AudioSize == "small") audio.setParameterByName("tileCount", count, false);
            SoundEvent.EndOneShot(audio);
        }

        internal bool HasPlayed(int cell) { return sounded.Contains(cell); }

        internal static GameObject GetRenderTile(ref Grid.ObjectLayerIndexer layers, int cell, int queryLayer) {
            var preview = tilePreview;
            if (preview != null && preview.visible.TryGetValue(cell, out var visual)) {
                var layer = visual.Placement == Placement.Replacement ? preview.def.ReplacementLayer : preview.def.TileLayer;
                if (queryLayer == (int)layer) return preview.def.BuildingUnderConstruction;
            }
            return layers[cell, queryLayer];
        }

        private void RefreshTileNeighbors(int cell) {
            Grid.CellToXY(cell, out int x, out int y);
            int right = Mathf.Min(x + 1, Grid.WidthInCells - 1);
            int top = Mathf.Min(y + 1, Grid.HeightInCells - 1);
            for (int row = Mathf.Max(0, y - 1); row <= top; row++) {
                for (int column = Mathf.Max(0, x - 1); column <= right; column++) {
                    tiles.Rebuild(def.TileLayer, Grid.XYToCell(column, row));
                }
            }
        }

        private void Remove(int cell, CellVisual visual) {
            if (tiles != null) {
                var world = World.Instance;
                if (!world || world.blockTileRenderer != tiles || !Grid.IsValidCell(cell)) return;
                tiles.RemoveBlock(def, visual.Placement == Placement.Replacement, SimHashes.Void, cell);
                RefreshTileNeighbors(cell);
            } else if (visual.Animation) {
                var ghost = visual.Animation.gameObject;
                ghost.SetActive(false);
                Object.Destroy(ghost);
            }
        }

        internal void Hide() {
            foreach (var cell in visible) Remove(cell.Key, cell.Value);
            visible.Clear();
            previousPath.Clear();
            next.Clear();
            if (tilePreview == this) tilePreview = null;
        }

        internal void Reset() {
            Hide();
            sounded.Clear();
            def = null;
            tiles = null;
            template = cursor = null;
            tileable = null;
            tileableTags = null;
            rotatable = null;
            sound = null;
        }
    }
}
