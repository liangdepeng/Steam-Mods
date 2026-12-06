using System;
using System.Collections.Generic;

namespace PreviewBuild {
    public enum Axis { Free, Horizontal, Vertical }

    public struct Point {
        public readonly int X, Y;
        public Point(int x, int y) { X = x; Y = y; }
    }

    public static class PreviewLine {
        public static Axis ResolveAxis(Point start, Point end, bool straight, Axis current) {
            if (!straight) return Axis.Free;
            if (current != Axis.Free) return current;
            int dx = Math.Abs(end.X - start.X), dy = Math.Abs(end.Y - start.Y);
            if (dx + dy == 0) return Axis.Free;
            return dx >= dy ? Axis.Horizontal : Axis.Vertical;
        }

        public static void Trace(Point start, Point end, Axis axis, List<Point> cells) {
            cells.Clear();
            int x = start.X, y = start.Y;
            int dx = axis == Axis.Vertical ? 0 : end.X - x;
            int dy = axis == Axis.Horizontal ? 0 : end.Y - y;
            int sx = Math.Sign(dx), sy = Math.Sign(dy);
            int width = Math.Abs(dx), height = Math.Abs(dy);
            int ix = 0, iy = 0;
            cells.Add(start);
            while (ix < width || iy < height) {
                // Compare the next grid boundary crossing on each axis. Ties go to X.
                if (ix < width && (iy == height || (2L * ix + 1) * height <= (2L * iy + 1) * width)) {
                    x += sx;
                    ix++;
                } else {
                    y += sy;
                    iy++;
                }
                cells.Add(new Point(x, y));
            }
        }
    }
}
