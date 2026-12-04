// Reads ALPHACAM objects into the plain types of PathReducer.Geometry / PathReducer.Optimisation.
using AlphaCAMMill;
using PathReducer.Geometry;
using PathReducer.Optimisation;
using AcamPath = AlphaCAMMill.Path;

namespace PathReducer.Acam
{
    internal static class AcamGeometry
    {
        public static Segment2D ToSegment(this Element e) =>
            new Segment2D(new Point2D(e.StartXG, e.StartYG), new Point2D(e.EndXG, e.EndYG), e.IsArc);

        public static Rect2D ToRect(this RectangleProperties r) => new Rect2D(r.Left, r.Right, r.Bottom, r.Top);

        /// <summary>
        /// First cutting element of the path. Deletes the path's leading and trailing rapids first,
        /// so the path is changed. Returns null when the path has no elements.
        /// </summary>
        public static Element FirstCuttingElement(this AcamPath path, ComScope scope)
        {
            path.DeleteRapids(true, true);
            return scope.Add(path.GetFirstElem());
        }

        /// <summary>Last cutting element of the path. Deletes the path's leading and trailing rapids first.</summary>
        public static Element LastCuttingElement(this AcamPath path, ComScope scope)
        {
            path.DeleteRapids(true, true);
            return scope.Add(path.GetLastElem());
        }

        /// <summary>The first and last cutting elements of a path, or false when it has none.</summary>
        public static bool TryGetEnds(this AcamPath path, ComScope scope, out PathEnds ends)
        {
            Element first = path.FirstCuttingElement(scope);
            Element last = path.LastCuttingElement(scope);
            if (first == null || last == null)
            {
                ends = default(PathEnds);
                return false;
            }
            ends = new PathEnds(first.ToSegment(), last.ToSegment());
            return true;
        }

        /// <summary>Deletes paths that are only rapids, or have no elements at all.</summary>
        public static void RemoveEmptyRapidOnlyPaths(this Paths paths, ComScope scope)
        {
            for (int i = paths.Count; i >= 1; i--)
            {
                AcamPath path = scope.Add(paths.Item(i));
                if (path.IsPathAllRapids || path.Elements == null)
                {
                    paths.Remove(path);
                    path.Delete();
                }
            }
        }

        /// <summary>True when any path of the collection is a toolpath (not geometry).</summary>
        public static bool ContainsToolpath(this Paths paths, ComScope scope)
        {
            for (int i = 1; i <= paths.Count; i++)
            {
                if (scope.Add(paths.Item(i)).IsToolPath)
                    return true;
            }
            return false;
        }
    }
}
