// Finds cuts that would be made twice because one straight line lies on top of another.
using System.Collections.Generic;
using PathReducer.Geometry;

namespace PathReducer.Optimisation
{
    public static class OverlapDetector
    {
        /// <summary>
        /// True when <paramref name="inner"/> lies on <paramref name="outer"/> (collinear, and both of inner's
        /// end points between outer's). Arcs never overlap. A point P is between A and B when AP + PB = AB.
        /// </summary>
        public static bool IsContainedIn(Segment2D inner, Segment2D outer, double tolerance)
        {
            if (inner.IsArc || outer.IsArc)
                return false;

            double ab = outer.Length;
            return IsBetween(outer, inner.Start, ab, tolerance) && IsBetween(outer, inner.End, ab, tolerance);
        }

        static bool IsBetween(Segment2D outer, Point2D p, double ab, double tolerance) =>
            GeometryMath.AreClose(ab, outer.Start.DistanceTo(p) + p.DistanceTo(outer.End), tolerance);

        /// <summary>
        /// Indexes of the segments to delete so that each cut is made once. Walking from the last segment to
        /// the first, every segment still kept removes the others that lie on it. Of two identical lines the
        /// earlier one is removed.
        /// </summary>
        public static IReadOnlyList<int> FindRedundant(IReadOnlyList<Segment2D> segments, double tolerance)
        {
            var removed = new bool[segments.Count];
            for (int i = segments.Count - 1; i >= 0; i--)
            {
                if (removed[i])
                    continue;
                for (int j = segments.Count - 1; j >= 0; j--)
                {
                    if (j != i && !removed[j] && IsContainedIn(segments[j], segments[i], tolerance))
                        removed[j] = true;
                }
            }

            var result = new List<int>();
            for (int i = 0; i < removed.Length; i++)
                if (removed[i])
                    result.Add(i);
            return result;
        }
    }
}
