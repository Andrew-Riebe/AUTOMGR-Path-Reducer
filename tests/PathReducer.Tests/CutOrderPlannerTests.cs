using System.Linq;
using PathReducer.Geometry;
using PathReducer.Optimisation;
using Xunit;

namespace PathReducer.Tests
{
    public class CutOrderPlannerTests
    {
        // A 100 x 100 sheet, centre (50, 50).
        static readonly Rect2D Sheet = new Rect2D(0, 100, 0, 100);

        static CutInfo Cut(int id, double x1, double y1, double x2, double y2) =>
            new CutInfo(id, new Point2D(x1, y1), new Point2D(x2, y2),
                        new Segment2D(new Point2D(x1, y1), new Point2D(x2, y2)));

        static int[] Ids(System.Collections.Generic.IEnumerable<PlannedCut> plan) => plan.Select(p => p.Id).ToArray();

        [Fact]
        public void Nothing_to_plan_gives_nothing()
        {
            Assert.Empty(CutOrderPlanner.Plan(new CutInfo[0], Sheet));
        }

        [Fact]
        public void A_cut_that_starts_nearer_the_centre_is_reversed_to_cut_inwards()
        {
            var plan = CutOrderPlanner.Plan(new[] { Cut(0, 50, 50, 100, 50) }, Sheet);
            Assert.True(plan[0].Reverse);
            Assert.Equal(new Point2D(100, 50).X, plan[0].Start.X);
        }

        [Fact]
        public void A_cut_that_starts_at_the_edge_is_left_alone()
        {
            var plan = CutOrderPlanner.Plan(new[] { Cut(0, 0, 50, 50, 50) }, Sheet);
            Assert.False(plan[0].Reverse);
        }

        [Fact]
        public void The_angle_is_the_cut_direction_in_whole_degrees()
        {
            var plan = CutOrderPlanner.Plan(new[] { Cut(0, 0, 0, 10, 10), Cut(1, 0, 20, 0, 10) }, Sheet);
            Assert.Equal(45, plan.Single(p => p.Id == 0).Angle);
            Assert.Equal(270, plan.Single(p => p.Id == 1).Angle);
        }

        [Fact]
        public void The_direction_with_the_most_cuts_goes_first()
        {
            var cuts = new[]
            {
                Cut(0, 0, 20, 100, 20),   // horizontal (angle 0), the only one of its direction...
                Cut(1, 10, 0, 10, 100),   // vertical (90)
                Cut(2, 20, 0, 20, 100),   // vertical
                Cut(3, 30, 0, 30, 100),   // vertical
            };
            var plan = CutOrderPlanner.Plan(cuts, Sheet);
            Assert.Equal(0, plan.Last().Id);
            Assert.All(plan.Take(3), p => Assert.Equal(90, p.Angle));
        }

        [Fact]
        public void Inside_a_direction_it_starts_outside_and_far_away_then_goes_to_the_nearest_cut()
        {
            // Four horizontal cuts, all cut left to right, stacked at y = 10, 20, 30, 90.
            var cuts = new[]
            {
                Cut(0, 0, 20, 100, 20),
                Cut(1, 0, 10, 100, 10),
                Cut(2, 0, 90, 100, 90),
                Cut(3, 0, 30, 100, 30),
            };
            var plan = CutOrderPlanner.Plan(cuts, Sheet);
            // Starts (x = 0) are outside nothing: all on the edge. Farthest from the centre first: y = 10 and
            // y = 90 tie on distance; the first in the list wins (y = 10). From there the nearest end-to-start
            // hop each time is 100 + dy, so the chain walks up the sheet: 10, 20, 30, then 90.
            Assert.Equal(new[] { 1, 0, 3, 2 }, Ids(plan));
        }

        [Fact]
        public void The_chain_measures_from_the_last_cut_not_from_the_first()
        {
            // All cuts run upwards (y 0 to 10) except cut 0, which starts outside the sheet so it goes first.
            //   0: x = 50 (starts below the sheet)   1: x = 30   2: x = 80   3: x = 0
            // From cut 0 the nearest start is cut 1. From cut 1 the nearest is cut 3 (31.6 away), not cut 2
            // (51.0). The legacy code measured every candidate from cut 0, which would give 0, 1, 2, 3.
            var cuts = new[]
            {
                Cut(0, 50, -10, 50, 10),
                Cut(1, 30, 0, 30, 10),
                Cut(2, 80, 0, 80, 10),
                Cut(3, 0, 0, 0, 10),
            };
            Assert.Equal(new[] { 0, 1, 3, 2 }, Ids(CutOrderPlanner.Plan(cuts, Sheet)));
        }

        [Fact]
        public void Every_cut_is_planned_exactly_once()
        {
            var cuts = Enumerable.Range(0, 20)
                .Select(i => Cut(i, i * 5, 0, i * 5 + 3, 100 - i))
                .ToArray();
            var plan = CutOrderPlanner.Plan(cuts, Sheet);
            Assert.Equal(Enumerable.Range(0, 20), Ids(plan).OrderBy(i => i));
        }
    }
}
