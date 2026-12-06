using System;
using System.Collections.Generic;
using PreviewBuild;

public static class LineTests {
    private static int cases;
    private static void Check(bool ok, string message) {
        if (!ok) throw new Exception(message);
        cases++;
    }
    private static void At(Point p, int x, int y) {
        Check(p.X == x && p.Y == y, "Wrong cell: expected " + x + "," + y);
    }
    public static int Run() {
        cases = 0;
        var s = new Point(10, 10);
        var line = new List<Point>();
        Axis axis = PreviewLine.ResolveAxis(s, s, true, Axis.Free);
        Check(axis == Axis.Free, "wait at origin");
        axis = PreviewLine.ResolveAxis(s, new Point(18,11), true, axis);
        Check(axis == Axis.Horizontal, "horizontal initial motion");
        axis = PreviewLine.ResolveAxis(s, new Point(14,18), true, axis);
        Check(axis == Axis.Horizontal, "retain horizontal");
        PreviewLine.Trace(s, new Point(14,18), axis, line);
        Check(line.Count == 5, "horizontal shrink");
        axis = PreviewLine.ResolveAxis(s, new Point(14,18), false, axis);
        Check(axis == Axis.Free, "release Shift while stationary");
        axis = PreviewLine.ResolveAxis(s, new Point(14,18), true, axis);
        Check(axis == Axis.Vertical, "relock on new axis");
        PreviewLine.Trace(s, new Point(14,21), axis, line);
        Check(line.Count == 12, "vertical length");
        At(line[11], 10, 21);
        Check(PreviewLine.ResolveAxis(s, new Point(13,13), true, Axis.Free) == Axis.Horizontal, "tie");
        PreviewLine.Trace(s, new Point(25,10), Axis.Free, line);
        Check(line.Count == 16, "overshoot");
        PreviewLine.Trace(s, new Point(21,10), Axis.Free, line);
        Check(line.Count == 12, "discard overshoot");
        At(line[11], 21, 10);
        PreviewLine.Trace(s, new Point(12,12), Axis.Free, line);
        At(line[1],11,10); At(line[2],11,11); At(line[3],12,11); At(line[4],12,12);
        foreach (Axis direction in Enum.GetValues(typeof(Axis))) {
            for (int dx = -24; dx <= 24; dx++) for (int dy = -24; dy <= 24; dy++) {
                PreviewLine.Trace(s, new Point(s.X+dx, s.Y+dy), direction, line);
                int x = direction == Axis.Vertical ? 0 : dx;
                int y = direction == Axis.Horizontal ? 0 : dy;
                Check(line.Count == Math.Abs(x)+Math.Abs(y)+1, "length");
                At(line[0], s.X, s.Y);
                At(line[line.Count-1], s.X+x, s.Y+y);
                for (int i = 1; i < line.Count; i++) {
                    int stepX = line[i].X-line[i-1].X, stepY = line[i].Y-line[i-1].Y;
                    Check(Math.Abs(stepX)+Math.Abs(stepY)==1 && stepX*x>=0 && stepY*y>=0, "non-adjacent or reversed step");
                }
            }
        }
        var gesture = new PreviewGesture();
        int orders = 0;
        gesture.Start();
        PreviewLine.Trace(s, new Point(25,10), Axis.Horizontal, line);
        Check(orders == 0 && gesture.Pending, "dragging creates no orders");
        PreviewLine.Trace(s, new Point(21,10), Axis.Horizontal, line);
        gesture.Commit(() => {
            orders += line.Count;
            gesture.Commit(() => orders++); // reentrant release
        });
        gesture.Commit(() => orders++);
        Check(orders == 12 && gesture.OwnsRelease && !gesture.Pending, "commit once");
        gesture.Start(); gesture.Cancel(); gesture.Commit(() => orders++);
        Check(orders == 12 && gesture.OwnsRelease, "release after cancellation");
        gesture.Reset();
        Check(!gesture.OwnsRelease && !gesture.Pending, "native gesture");
        gesture.Block(); gesture.Commit(() => orders++);
        Check(orders == 12 && gesture.OwnsRelease, "UI press");
        gesture.Start();
        try { gesture.Commit(() => { throw new InvalidOperationException(); }); } catch (InvalidOperationException) {}
        Check(!gesture.Pending, "exception cannot replay gesture");
        return cases;
    }
}
