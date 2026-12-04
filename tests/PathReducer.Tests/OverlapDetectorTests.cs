using System.Linq;
using PathReducer.Geometry;
using PathReducer.Optimisation;
using Xunit;

namespace PathReducer.Tests
{
    public class OverlapDetectorTests
    {
        const double Tol = 0.005;

        static Segment2D Line(double x1, double y1, double x2, double y2, bool arc = false) =>
            new Segment2D(new Point2D(x1, y1), new Point2D(x2, y2), arc);

        [Fact]
        public void A_short_line_on_a_long_one_is_contained()
        {
            Assert.True(OverlapDetector.IsContainedIn(Line(2, 0, 5, 0), Line(0, 0, 10, 0), Tol));
        }

        [Fact]
        public void Direction_does_not_matter()
        {
            Assert.True(OverlapDetector.IsContainedIn(Line(5, 0, 2, 0), Line(0, 0, 10, 0), Tol));
        }

        [Fact]
        public void The_long_line_is_not_contained_in_the_short_one()
        {
            Assert.False(OverlapDetector.IsContainedIn(Line(0, 0, 10, 0), Line(2, 0, 5, 0), Tol));
        }

        [Fact]
        public void A_line_that_only_partly_overlaps_is_not_contained()
        {
            Assert.False(OverlapDetector.IsContainedIn(Line(5, 0, 15, 0), Line(0, 0, 10, 0), Tol));
        }

        [Fact]
        public void A_parallel_line_beside_it_is_not_contained()
        {
            Assert.False(OverlapDetector.IsContainedIn(Line(2, 1, 5, 1), Line(0, 0, 10, 0), Tol));
        }

        [Fact]
        public void Arcs_never_overlap()
        {
            Assert.False(OverlapDetector.IsContainedIn(Line(2, 0, 5, 0, arc: true), Line(0, 0, 10, 0), Tol));
            Assert.False(OverlapDetector.IsContainedIn(Line(2, 0, 5, 0), Line(0, 0, 10, 0, arc: true), Tol));
        }

        [Fact]
        public void FindRedundant_removes_the_inner_lines_and_keeps_the_outer_one()
        {
            var segments = new[]
            {
                Line(2, 0, 4, 0),    // 0: inside 1
                Line(0, 0, 10, 0),   // 1: kept
                Line(0, 5, 10, 5),   // 2: elsewhere
                Line(6, 0, 9, 0),    // 3: inside 1
            };
            Assert.Equal(new[] { 0, 3 }, OverlapDetector.FindRedundant(segments, Tol).ToArray());
        }

        [Fact]
        public void FindRedundant_keeps_exactly_one_of_two_identical_lines()
        {
            var segments = new[] { Line(0, 0, 10, 0), Line(10, 0, 0, 0) };
            var removed = OverlapDetector.FindRedundant(segments, Tol);
            Assert.Single(removed);
            Assert.Equal(0, removed[0]);
        }

        [Fact]
        public void FindRedundant_of_nothing_is_nothing()
        {
            Assert.Empty(OverlapDetector.FindRedundant(new Segment2D[0], Tol));
        }
    }
}
