// Decides whether two toolpaths meet end to end in a straight line, so they can be joined into one cut.
using PathReducer.Geometry;

namespace PathReducer.Optimisation
{
    /// <summary>A toolpath reduced to its first and last cutting element (rapids already removed).</summary>
    public readonly struct PathEnds
    {
        public PathEnds(Segment2D first, Segment2D last) { First = first; Last = last; }

        public Segment2D First { get; }
        public Segment2D Last { get; }
    }

    public readonly struct JoinMatch
    {
        public JoinMatch(bool found, bool atStart, bool otherNeedsReversing)
        {
            Found = found; AtStart = atStart; OtherNeedsReversing = otherNeedsReversing;
        }

        public bool Found { get; }
        /// <summary>The other path goes on the start of this path (AddPathToStart), not the end.</summary>
        public bool AtStart { get; }
        /// <summary>The other path must be reversed before it is added.</summary>
        public bool OtherNeedsReversing { get; }
    }

    public static class JoinMatcher
    {
        /// <summary>
        /// Direction of the toolpaths doesn't matter, so all four end-to-end combinations are tried.
        /// A join needs the touching ends to be within <paramref name="tolerance"/> and the two elements
        /// at the join to be parallel (so the result is still one straight cut).
        /// </summary>
        public static JoinMatch Match(PathEnds path, PathEnds other, bool ignoreArcs, double tolerance)
        {
            // start to start: reverse the other path, put it before this one
            if (Touches(path.First.Start, other.First.Start, path.First, other.First, ignoreArcs, tolerance))
                return new JoinMatch(true, atStart: true, otherNeedsReversing: true);

            // start to end: the other path already leads into this one
            if (Touches(path.First.Start, other.Last.End, path.First, other.Last, ignoreArcs, tolerance))
                return new JoinMatch(true, atStart: true, otherNeedsReversing: false);

            // end to start: this path already leads into the other one
            if (Touches(path.Last.End, other.First.Start, path.Last, other.First, ignoreArcs, tolerance))
                return new JoinMatch(true, atStart: false, otherNeedsReversing: false);

            // end to end: reverse the other path, put it after this one
            if (Touches(path.Last.End, other.Last.End, path.Last, other.Last, ignoreArcs, tolerance))
                return new JoinMatch(true, atStart: false, otherNeedsReversing: true);

            return new JoinMatch(false, false, false);
        }

        static bool Touches(Point2D a, Point2D b, Segment2D elemA, Segment2D elemB, bool ignoreArcs, double tolerance) =>
            a.IsCloseTo(b, tolerance)
            && (!ignoreArcs || (!elemA.IsArc && !elemB.IsArc))
            && GeometryMath.AreParallel(elemA, elemB, tolerance);
    }
}
