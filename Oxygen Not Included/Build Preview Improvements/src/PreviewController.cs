using System.Collections.Generic;
using UnityEngine;

namespace PreviewBuild {
    public sealed class PreviewController : MonoBehaviour {
        private static readonly HashSet<string> Supported = new HashSet<string> {
            LadderConfig.ID, FirePoleConfig.ID, LadderFastConfig.ID,
            ThermalBlockConfig.ID, StorageTileConfig.ID,
            "Tile", "InsulationTile", "MeshTile", "GasPermeableMembrane",
            "MetalTile", "BunkerTile", "PlasticTile", "GlassTile", "CarpetTile", "FarmTile", "SnowTile", "WoodTile", "RubberTile"
        };
        private readonly List<Point> path = new List<Point>();
        private readonly List<Placement> placements = new List<Placement>();
        private readonly ConstructionPreview preview = new ConstructionPreview();
        private UnityEngine.EventSystems.EventSystem suspendedEvents;
        private BuildTool tool;
        private BuildingDef def;
        private Orientation orientation;
        private string facade;
        private int world, lastValidationFrame;
        private Point start, endpoint;
        private Axis axis;
        private int soundedCommitCell = Grid.InvalidCell;
        private readonly PreviewGesture gesture = new PreviewGesture();
        internal bool Capturing { get { return gesture.Pending; } }

        private void Awake() {
            tool = GetComponent<BuildTool>();
        }

        private bool Available() {
            return tool && PlayerController.Instance && PlayerController.Instance.ActiveTool == tool
                && Native.Def(tool) != null && Supported.Contains(Native.Def(tool).PrefabID);
        }


        internal bool Begin(Vector3 pos) {
            if (Capturing) return true;
            gesture.Reset();
            if (!Available() || KInputManager.currentControllerIsGamepad) return false;
            var visualizer = Native.Ghost(tool);
            var selected = Native.Materials(tool);
            var active = ClusterManager.Instance ? ClusterManager.Instance.activeWorld : null;
            if (!visualizer || !active || selected == null || selected.Count == 0) {
                gesture.Block();
                return true;
            }
            var coordinate = Grid.PosToXY(Native.Clamp(tool, pos, active));
            def = Native.Def(tool);
            if (!preview.Begin(def, visualizer)) return false;
            orientation = tool.GetBuildingOrientation;
            facade = Native.Facade(tool);

            world = ClusterManager.Instance.activeWorldId;
            start = new Point(coordinate.X, coordinate.Y);
            axis = Axis.Free;
            gesture.Start();
            Refresh(pos, true);
            if (!Capturing) return true;
            Native.Focused(tool) = true;
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events && events.isActiveAndEnabled && KScreenManager.Instance != null) {
                suspendedEvents = events;
                KScreenManager.Instance.SetEventSystemEnabled(false);
            }
            return true;
        }

        private bool SameContext() {
            if (!Available() || KInputManager.currentControllerIsGamepad ||
                !ClusterManager.Instance || ClusterManager.Instance.activeWorldId != world ||
                !ClusterManager.Instance.activeWorld || !Native.Ghost(tool) || Native.Def(tool) != def
                || tool.GetBuildingOrientation != orientation || Native.Facade(tool) != facade) return false;
            var selected = Native.Materials(tool);
            return selected != null && selected.Count > 0;
        }

        private Placement Evaluate(int cell) {
            if (!Grid.IsValidCellInWorld(cell, world) || !Grid.IsVisible(cell)) return Placement.Invalid;
            string reason;
            var ghost = Native.Ghost(tool);
            if (!ghost) return Placement.Invalid;
            if (def.IsValidPlaceLocation(ghost, cell, orientation, out reason)) return Placement.Normal;
            if (def.ReplacementLayer == ObjectLayer.NumLayers || def.IsReplacementLayerOccupied(cell)) return Placement.Invalid;
            var candidate = def.GetReplacementCandidate(cell);
            if (!candidate || !def.CanReplace(candidate)) return Placement.Invalid;
            var existing = candidate.GetComponent<BuildingComplete>();
            if (!existing || !existing.Def || !existing.Def.Replaceable) return Placement.Invalid;
            if (existing.Def == def) {
                var element = candidate.GetComponent<PrimaryElement>();
                if (!element || element.Element == null || element.Element.tag == Native.Materials(tool)[0]) return Placement.Invalid;
            }
            return def.IsValidReplaceLocation(Grid.CellToPosCBC(cell, def.SceneLayer), orientation, def.ReplacementLayer, def.ObjectLayer)
                ? Placement.Replacement : Placement.Invalid;
        }

        private void Refresh(Vector3 pos, bool force) {
            var active = ClusterManager.Instance.activeWorld;
            pos = Native.Clamp(tool, pos, active);
            var coordinate = Grid.PosToXY(pos);
            var end = new Point(coordinate.X, coordinate.Y);
            var key = Global.GetInputManager().GetDefaultController().GetInputForAction(Action.DragStraight);
            Axis next = PreviewLine.ResolveAxis(start, end, Input.GetKey((KeyCode)key), axis);
            bool changed = force || end.X != endpoint.X || end.Y != endpoint.Y || axis != next;
            endpoint = end;
            axis = next;
            if (changed) PreviewLine.Trace(start, end, axis, path);
            if (!changed && Time.frameCount - lastValidationFrame < 6) return;
            lastValidationFrame = Time.frameCount;
            if (changed) {
                var tip = path[path.Count - 1];
                Native.MoveGhost(tool, Grid.CellToPosCBC(Grid.XYToCell(tip.X, tip.Y), def.SceneLayer));
            }
            placements.Clear();
            foreach (var p in path) placements.Add(Evaluate(Grid.XYToCell(p.X, p.Y)));
            preview.Update(path, placements, tool);
        }

        internal Vector3 GhostPosition(Vector3 original) {
            if (!Capturing || path.Count == 0) return original;
            var tip = path[path.Count - 1];
            return Grid.CellToPosCBC(Grid.XYToCell(tip.X, tip.Y), def.SceneLayer);
        }

        internal bool Finish(Vector3 pos) {
            if (!gesture.OwnsRelease) return false;
            if (!Capturing) return true;
            try {
                RestoreEvents();
                if (!Application.isFocused || !SameContext() || Input.GetMouseButton(1) || Input.GetKeyDown(KeyCode.Escape)) return true;
                Refresh(pos, true);
                gesture.Commit(PlaceSnapshot);
            } finally { Cancel(); }
            return true;
        }

        private void PlaceSnapshot() {
            preview.Hide();
            Native.LastDrag(tool) = Grid.InvalidCell;
            for (int i = 0; i < path.Count; i++) {
                var p = path[i];
                int cell = Grid.XYToCell(p.X, p.Y);
                if (!SameContext()) break;
                if (!Grid.IsValidCell(cell) || !Grid.IsVisible(cell)) continue;
                soundedCommitCell = preview.HasPlayed(cell) ? cell : Grid.InvalidCell;
                try { Native.Place(tool, cell); }
                finally { soundedCommitCell = Grid.InvalidCell; }
            }
        }

        internal bool AlreadyPlayed(Vector3 position) {
            return soundedCommitCell != Grid.InvalidCell && soundedCommitCell == Grid.PosToCell(position);
        }

        private void RestoreEvents() {
            if (suspendedEvents) suspendedEvents.enabled = true;
            suspendedEvents = null;
        }

        internal void Cancel() {
            gesture.Cancel();
            RestoreEvents();
            path.Clear();
            placements.Clear();
            preview.Reset();
        }

        private void LateUpdate() {
            if (!Capturing) return;
            if (!SameContext() || !Application.isFocused || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) {
                Cancel();
                return;
            }

            if (!Input.GetMouseButton(0)) { Cancel(); return; }
            Refresh(Native.Cursor(PlayerController.Instance), false);
        }

        private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        private void OnDisable() { Cancel(); }
    }
}
