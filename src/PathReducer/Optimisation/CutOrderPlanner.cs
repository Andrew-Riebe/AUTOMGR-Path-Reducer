// Plans the order and direction of straight cuts on one sheet, to the customer's requirements:
//   - cut from the outside of the sheet towards the inside,
//   - cut parallel lines together, the direction with the most cuts first,
//   - inside a direction, start outside the sheet and far from its centre, then always go to the cut
//     that is closest to where the last one ended.
using System;
using System.Collections.Generic;
using System.Linq;
using PathReducer.Geometry;

namespace PathReducer.Optimisation
{
    /// <summary>A cut to be ordered. <see cref="Id"/> is the caller's own key (an index into its list of paths).</summary>
    public readonly struct CutInfo
    {
        public CutInfo(int id, Point2D start, Point2D end, Segment2D firstElement)
        {
            Id = id; Start = start; End = end; FirstElement = firstElement;
        }

        public int Id { get; }
        public Point2D Start { get; }
        public Point2D End { get; }
        /// <summary>The first cutting element; its direction gives the cut's angle.</summary>
        public Segment2D FirstElement { get; }
    }

    public sealed class PlannedCut
    {
        public int Id { get; set; }
        /// <summary>The cut starts nearer the sheet centre than it ends, so it must be reversed.</summary>
        public bool Reverse { get; set; }
        /// <summary>Cut direction in whole degrees, 0 to 359.</summary>
        public double Angle { get; set; }
        public double DistanceFromSheetCentre { get; set; }
        public bool StartsOutsideSheet { get; set; }
        /// <summary>Where the cut starts once <see cref="Reverse"/> is applied.</summary>
        public Point2D Start { get; set; }
        public Point2D End { get; set; }
    }

    public static class CutOrderPlanner
    {
        /// <summary>Returns the cuts in the order to machine them, each with whether to reverse it first.</summary>
        public static IReadOnlyList<PlannedCut> Plan(IReadOnlyList<CutInfo> cuts, Rect2D sheet)
        {
            Point2D centre = sheet.Center;
            var planned = new List<PlannedCut>(cuts.Count);

            foreach (CutInfo cut in cuts)
            {
                double startDistance = centre.DistanceTo(cut.Start);
                double endDistance = centre.DistanceTo(cut.End);

                // Starting nearer the centre means cutting from the inside out. Reverse, so we cut from
                // the outside in.
                bool reverse = startDistance < endDistance;
                Point2D start = reverse ? cut.End : cut.Start;
                Point2D end = reverse ? cut.Start : cut.End;

                double angle = GeometryMath.NormaliseAngle(Math.Round(
                    GeometryMath.AngleBetween(1, 0, cut.FirstElement.DirectionX, cut.FirstElement.DirectionY), 0));

                planned.Add(new PlannedCut
                {
                    Id = cut.Id,
                    Reverse = reverse,
                    Angle = angle,
                    DistanceFromSheetCentre = Math.Max(startDistance, endDistance),
                    StartsOutsideSheet = !sheet.ContainsOrTouches(start),
                    Start = start,
                    End = end,
                });
            }

            // Groups with the most cuts first (the sort is stable, so equal groups stay in angle order).
            var groups = planned
                .OrderBy(c => c.Angle)
                .GroupBy(c => c.Angle)
                .Select(g => g.ToList())
                .OrderByDescending(g => g.Count);

            var result = new List<PlannedCut>(planned.Count);
            foreach (List<PlannedCut> group in groups)
                result.AddRange(OrderGroup(group));
            return result;
        }

        static IEnumerable<PlannedCut> OrderGroup(List<PlannedCut> group)
        {
            PlannedCut current = group
                .OrderByDescending(c => c.StartsOutsideSheet)
                .ThenByDescending(c => c.DistanceFromSheetCentre)
                .First();
            group.Remove(current);
            yield return current;

            while (group.Count > 0)
            {
                PlannedCut last = current;
                current = group.OrderBy(c => last.End.DistanceTo(c.Start)).First();
                group.Remove(current);
                yield return current;
            }
        }
    }
}
