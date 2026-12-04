using System;

namespace PathReducer.Geometry
{
    public static class GeometryMath
    {
        /// <summary>The tolerance the legacy extension used when none is configured.</summary>
        public const double DefaultTolerance = 0.005;

        public static bool AreClose(double a, double b, double tolerance) => Math.Abs(a - b) < tolerance;

        /// <summary>Maps any angle in degrees to [0, 360).</summary>
        public static double NormaliseAngle(double degrees)
        {
            double result = degrees % 360;
            if (result < 0)
                result += 360;
            return result;
        }

        /// <summary>Signed angle in degrees, from vector 1 to vector 2, in (-180, 180].</summary>
        public static double AngleBetween(double x1, double y1, double x2, double y2)
        {
            double cross = x1 * y2 - y1 * x2;
            double dot = x1 * x2 + y1 * y2;
            return Math.Atan2(cross, dot) * 180.0 / Math.PI;
        }

        /// <summary>True when two directions are parallel (0 or 180 degrees apart).</summary>
        public static bool AreParallel(Segment2D a, Segment2D b, double tolerance)
        {
            double angle = Math.Abs(AngleBetween(a.DirectionX, a.DirectionY, b.DirectionX, b.DirectionY));
            return AreClose(angle, 0, tolerance) || AreClose(angle, 180, tolerance);
        }
    }
}
