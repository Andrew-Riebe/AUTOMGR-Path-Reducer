// Plain 2D geometry types. No ALPHACAM or WPF types, so tests\PathReducer.Tests can reach them.
using System;

namespace PathReducer.Geometry
{
    public readonly struct Point2D
    {
        public Point2D(double x, double y) { X = x; Y = y; }

        public double X { get; }
        public double Y { get; }

        public double DistanceTo(Point2D other)
        {
            double dx = other.X - X, dy = other.Y - Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public bool IsCloseTo(Point2D other, double tolerance) =>
            GeometryMath.AreClose(X, other.X, tolerance) && GeometryMath.AreClose(Y, other.Y, tolerance);

        public override string ToString() => $"({X}, {Y})";
    }

    /// <summary>One element of a toolpath: a straight line or an arc, reduced to what the optimiser needs.</summary>
    public readonly struct Segment2D
    {
        public Segment2D(Point2D start, Point2D end, bool isArc = false) { Start = start; End = end; IsArc = isArc; }

        public Point2D Start { get; }
        public Point2D End { get; }
        public bool IsArc { get; }
        public double Length => Start.DistanceTo(End);
        public double DirectionX => End.X - Start.X;
        public double DirectionY => End.Y - Start.Y;
    }

    /// <summary>An axis-aligned rectangle, such as a nested sheet.</summary>
    public readonly struct Rect2D
    {
        public Rect2D(double left, double right, double bottom, double top)
        {
            Left = left; Right = right; Bottom = bottom; Top = top;
        }

        public double Left { get; }
        public double Right { get; }
        public double Bottom { get; }
        public double Top { get; }
        public Point2D Center => new Point2D((Left + Right) / 2, (Bottom + Top) / 2);

        /// <summary>Inside the rectangle or on its edge.</summary>
        public bool ContainsOrTouches(Point2D p) =>
            p.X >= Left && p.X <= Right && p.Y >= Bottom && p.Y <= Top;

        /// <summary>Strictly inside: a point on the edge is not.</summary>
        public bool ContainsStrictly(Point2D p, double epsilon = 1e-9) =>
            p.X > Left + epsilon && p.X < Right - epsilon && p.Y > Bottom + epsilon && p.Y < Top - epsilon;

        /// <summary>Inside the rectangle shrunk by <paramref name="inset"/> on every side.</summary>
        public bool ContainsInset(Point2D p, double inset) =>
            p.X >= Left + inset && p.X <= Right - inset && p.Y >= Bottom + inset && p.Y <= Top - inset;
    }
}
