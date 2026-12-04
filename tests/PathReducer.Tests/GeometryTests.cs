using PathReducer.Geometry;
using Xunit;

namespace PathReducer.Tests
{
    public class GeometryTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(360, 0)]
        [InlineData(-90, 270)]
        [InlineData(450, 90)]
        [InlineData(-720, 0)]
        public void NormaliseAngle_maps_into_0_to_360(double angle, double expected)
        {
            Assert.Equal(expected, GeometryMath.NormaliseAngle(angle), 9);
        }

        [Theory]
        [InlineData(1, 0, 0, 1, 90)]
        [InlineData(1, 0, 0, -1, -90)]
        [InlineData(1, 0, 1, 0, 0)]
        [InlineData(1, 0, -1, 0, 180)]
        [InlineData(1, 0, 1, 1, 45)]
        public void AngleBetween_is_signed_degrees(double x1, double y1, double x2, double y2, double expected)
        {
            Assert.Equal(expected, GeometryMath.AngleBetween(x1, y1, x2, y2), 9);
        }

        [Fact]
        public void AreParallel_accepts_both_directions_and_rejects_others()
        {
            var right = new Segment2D(new Point2D(0, 0), new Point2D(10, 0));
            var left = new Segment2D(new Point2D(10, 0), new Point2D(0, 0));
            var up = new Segment2D(new Point2D(0, 0), new Point2D(0, 10));
            Assert.True(GeometryMath.AreParallel(right, right, 0.005));
            Assert.True(GeometryMath.AreParallel(right, left, 0.005));
            Assert.False(GeometryMath.AreParallel(right, up, 0.005));
        }

        [Fact]
        public void Point_distance_and_closeness()
        {
            var a = new Point2D(0, 0);
            Assert.Equal(5, a.DistanceTo(new Point2D(3, 4)), 9);
            Assert.True(a.IsCloseTo(new Point2D(0.001, -0.001), 0.005));
            Assert.False(a.IsCloseTo(new Point2D(0.01, 0), 0.005));
        }

        [Fact]
        public void Rect_edge_rules_differ_as_the_legacy_helpers_did()
        {
            var rect = new Rect2D(0, 100, 0, 50);
            var onEdge = new Point2D(0, 25);
            var nearEdge = new Point2D(0.001, 25);

            Assert.True(rect.ContainsOrTouches(onEdge));
            Assert.False(rect.ContainsStrictly(onEdge));
            Assert.True(rect.ContainsStrictly(nearEdge));
            Assert.False(rect.ContainsInset(nearEdge, 0.005));
            Assert.True(rect.ContainsInset(new Point2D(1, 25), 0.005));
            Assert.False(rect.ContainsOrTouches(new Point2D(-0.001, 25)));
        }

        [Fact]
        public void Rect_centre()
        {
            Assert.Equal(new Point2D(50, 25).X, new Rect2D(0, 100, 0, 50).Center.X);
            Assert.Equal(25, new Rect2D(0, 100, 0, 50).Center.Y);
        }
    }
}
