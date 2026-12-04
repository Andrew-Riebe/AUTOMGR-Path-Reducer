using PathReducer.Geometry;
using PathReducer.Optimisation;
using Xunit;

namespace PathReducer.Tests
{
    public class JoinMatcherTests
    {
        const double Tol = 0.005;

        static PathEnds Line(double x1, double y1, double x2, double y2, bool arc = false)
        {
            var seg = new Segment2D(new Point2D(x1, y1), new Point2D(x2, y2), arc);
            return new PathEnds(seg, seg);
        }

        [Fact]
        public void End_to_start_in_line_joins_after_this_path_without_reversing()
        {
            var m = JoinMatcher.Match(Line(0, 0, 10, 0), Line(10, 0, 20, 0), true, Tol);
            Assert.True(m.Found);
            Assert.False(m.AtStart);
            Assert.False(m.OtherNeedsReversing);
        }

        [Fact]
        public void Start_to_end_in_line_joins_before_this_path_without_reversing()
        {
            var m = JoinMatcher.Match(Line(10, 0, 20, 0), Line(0, 0, 10, 0), true, Tol);
            Assert.True(m.Found);
            Assert.True(m.AtStart);
            Assert.False(m.OtherNeedsReversing);
        }

        [Fact]
        public void Start_to_start_reverses_the_other_and_joins_before()
        {
            var m = JoinMatcher.Match(Line(0, 0, 10, 0), Line(0, 0, -10, 0), true, Tol);
            Assert.True(m.Found);
            Assert.True(m.AtStart);
            Assert.True(m.OtherNeedsReversing);
        }

        [Fact]
        public void End_to_end_reverses_the_other_and_joins_after()
        {
            var m = JoinMatcher.Match(Line(0, 0, 10, 0), Line(20, 0, 10, 0), true, Tol);
            Assert.True(m.Found);
            Assert.False(m.AtStart);
            Assert.True(m.OtherNeedsReversing);
        }

        [Fact]
        public void A_corner_is_not_joined()
        {
            Assert.False(JoinMatcher.Match(Line(0, 0, 10, 0), Line(10, 0, 10, 10), true, Tol).Found);
        }

        [Fact]
        public void Paths_that_do_not_touch_are_not_joined()
        {
            Assert.False(JoinMatcher.Match(Line(0, 0, 10, 0), Line(11, 0, 20, 0), true, Tol).Found);
        }

        [Fact]
        public void Ends_within_tolerance_touch()
        {
            Assert.True(JoinMatcher.Match(Line(0, 0, 10, 0), Line(10.003, 0, 20, 0), true, Tol).Found);
        }

        [Fact]
        public void Arcs_are_skipped_when_asked_and_joined_otherwise()
        {
            Assert.False(JoinMatcher.Match(Line(0, 0, 10, 0), Line(10, 0, 20, 0, arc: true), true, Tol).Found);
            Assert.True(JoinMatcher.Match(Line(0, 0, 10, 0), Line(10, 0, 20, 0, arc: true), false, Tol).Found);
        }

        [Fact]
        public void The_far_end_of_a_two_element_path_is_used_for_the_end_match()
        {
            var twoElements = new PathEnds(
                new Segment2D(new Point2D(0, 0), new Point2D(5, 0)),
                new Segment2D(new Point2D(5, 0), new Point2D(10, 0)));
            var m = JoinMatcher.Match(twoElements, Line(10, 0, 20, 0), true, Tol);
            Assert.True(m.Found);
            Assert.False(m.AtStart);
        }
    }
}
