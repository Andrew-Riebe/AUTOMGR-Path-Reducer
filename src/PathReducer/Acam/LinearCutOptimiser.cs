// "Linear" optimisation: turns the toolpaths of every nested sheet into as few, as long straight cuts as
// possible, each cut made once, in the order the customer wants (see Optimisation\CutOrderPlanner.cs).
//
// The geometry decisions are made by the pure code in PathReducer.Optimisation. This class only reads
// ALPHACAM's paths into it and applies the answers.
using System.Collections.Generic;
using System.Linq;
using ACAMNESTLib;
using AlphaCAMMill;
using PathReducer.Geometry;
using PathReducer.Optimisation;
using AcamPath = AlphaCAMMill.Path;

namespace PathReducer.Acam
{
    internal sealed class LinearCutOptimiser
    {
        readonly App _app;
        readonly double _tolerance;

        public LinearCutOptimiser(App app, double tolerance)
        {
            _app = app;
            _tolerance = tolerance;
        }

        public void Run()
        {
            using (var scope = new ComScope())
            {
                IReadOnlyList<NestSheet> sheets = NestSheetReader.GetSheets(_app, scope);
                if (sheets.Count == 0)
                    return;

                Drawing drawing = scope.Add(_app.ActiveDrawing);
                for (int i = 0; i < sheets.Count; i++)
                {
                    SheetData sheet = NestSheetReader.ReadToolpaths(sheets[i], i + 1, scope);
                    if (sheet == null)
                        continue;

                    // Explode every toolpath into single elements, then break them where they cross.
                    Paths exploded = scope.Add(Explode(sheet.Toolpaths, drawing, scope));
                    Paths broken = scope.Add(BreakAll(exploded, drawing, scope));

                    RemoveOutsideSheet(sheet.Outline, broken, scope);
                    RemoveDuplicateCuts(broken, scope);
                    JoinStraightCuts(broken, scope);
                    Reorder(sheet.Outline, broken, drawing, scope);
                }

                drawing.OrderToolPathsInNestedSheets();
            }
        }

        static Paths Explode(Paths toolpaths, Drawing drawing, ComScope scope)
        {
            Paths result = drawing.CreatePathCollection();
            for (int i = 1; i <= toolpaths.Count; i++)
            {
                AcamPath path = scope.Add(toolpaths.Item(i));
                AddCuttingPaths(scope.Add(path.Explode()), result, scope);
            }
            return result;
        }

        static Paths BreakAll(Paths toolpaths, Drawing drawing, ComScope scope)
        {
            Paths result = drawing.CreatePathCollection();
            for (int i = toolpaths.Count; i >= 1; i--)
            {
                AcamPath path = scope.Add(toolpaths.Item(i));
                AddCuttingPaths(scope.Add(toolpaths.BreakPath(path)), result, scope);
            }
            return result;
        }

        /// <summary>Copies the paths that cut something into <paramref name="target"/> and deletes the rest.</summary>
        static void AddCuttingPaths(Paths source, Paths target, ComScope scope)
        {
            for (int i = 1; i <= source.Count; i++)
            {
                AcamPath path = scope.Add(source.Item(i));
                if (!path.IsPathAllRapids && scope.Add(path.Elements) != null)
                    target.Add(path);
                else
                    path.Delete();
            }
        }

        /// <summary>Deletes the toolpaths that are completely outside the sheet.</summary>
        void RemoveOutsideSheet(AcamPath outline, Paths toolpaths, ComScope scope)
        {
            RectangleProperties rectProperties = scope.Add(outline.GetRectangleProperties());
            Rect2D? rect = rectProperties?.ToRect();

            for (int i = toolpaths.Count; i >= 1; i--)
            {
                AcamPath path = scope.Add(toolpaths.Item(i));
                bool outside;
                if (rect.HasValue)
                {
                    // A path with neither end on the sheet is outside it.
                    Element first = path.FirstCuttingElement(scope);
                    if (first == null)
                        continue;
                    Segment2D seg = first.ToSegment();
                    outside = !rect.Value.ContainsOrTouches(seg.Start) && !rect.Value.ContainsOrTouches(seg.End);
                }
                else
                {
                    outside = path.TestInsidePath(outline) == AcamResult.acamResultFALSE
                              && !path.TestIntersectPath(outline, 0, 0);
                }

                if (outside)
                {
                    toolpaths.Remove(path);
                    path.Delete();
                }
            }
        }

        /// <summary>Deletes every cut that lies on top of another one, so each line is cut once.</summary>
        void RemoveDuplicateCuts(Paths toolpaths, ComScope scope)
        {
            // The paths are single elements by now, so the first element is the whole cut.
            var paths = new List<AcamPath>();
            var segments = new List<Segment2D>();
            for (int i = 1; i <= toolpaths.Count; i++)
            {
                AcamPath path = scope.Add(toolpaths.Item(i));
                Element first = path.FirstCuttingElement(scope);
                paths.Add(path);
                // A path without elements can't overlap anything: treat it like an arc.
                segments.Add(first != null ? first.ToSegment() : new Segment2D(default(Point2D), default(Point2D), isArc: true));
            }

            foreach (int index in OverlapDetector.FindRedundant(segments, _tolerance))
            {
                toolpaths.Remove(paths[index]);
                paths[index].Delete();
            }
        }

        /// <summary>Joins cuts that meet end to end in a straight line into one cut.</summary>
        void JoinStraightCuts(Paths toolpaths, ComScope scope)
        {
            toolpaths.RemoveEmptyRapidOnlyPaths(scope);

            var paths = new List<AcamPath>();
            for (int i = 1; i <= toolpaths.Count; i++)
                paths.Add(scope.Add(toolpaths.Item(i)));

            for (int i = paths.Count - 1; i >= 0; i--)
            {
                AcamPath joining = paths[i];
                bool joinedSomething;
                do
                {
                    joinedSomething = false;
                    for (int j = paths.Count - 1; j >= 0; j--)
                    {
                        if (j == i)
                            continue;

                        AcamPath other = paths[j];
                        if (!joining.TryGetEnds(scope, out PathEnds joiningEnds) || !other.TryGetEnds(scope, out PathEnds otherEnds))
                            continue;

                        JoinMatch match = JoinMatcher.Match(joiningEnds, otherEnds, ignoreArcs: true, tolerance: _tolerance);
                        if (!match.Found)
                            continue;

                        if (match.OtherNeedsReversing)
                            other.Reverse();
                        if (match.AtStart)
                            joining.AddPathToStart(other);
                        else
                            joining.AddPath(other);

                        toolpaths.Remove(other);
                        other.Delete();
                        paths.RemoveAt(j);
                        if (j < i)
                            i--;
                        joinedSomething = true;
                    }
                }
                while (joinedSomething);
            }
        }

        /// <summary>Puts the cuts in the order given by <see cref="CutOrderPlanner"/>, reversing those that need it.</summary>
        void Reorder(AcamPath outline, Paths toolpaths, Drawing drawing, ComScope scope)
        {
            var paths = new List<AcamPath>();
            var cuts = new List<CutInfo>();
            for (int i = 1; i <= toolpaths.Count; i++)
            {
                AcamPath path = scope.Add(toolpaths.Item(i));
                if (!path.TryGetEnds(scope, out PathEnds ends))
                    continue;

                cuts.Add(new CutInfo(paths.Count, ends.First.Start, ends.Last.End, ends.First));
                paths.Add(path);
            }
            if (paths.Count == 0)
                return;

            // The same rectangle RemoveOutsideSheet uses, so the centre and the edge agree.
            RectangleProperties rectProperties = scope.Add(outline.GetRectangleProperties());
            Rect2D sheet = rectProperties != null
                ? rectProperties.ToRect()
                : new Rect2D(outline.MinXL, outline.MaxXL, outline.MinYL, outline.MaxYL);
            IReadOnlyList<PlannedCut> plan = CutOrderPlanner.Plan(cuts, sheet);

            Paths ordered = scope.Add(drawing.CreatePathCollection());
            foreach (PlannedCut cut in plan)
            {
                AcamPath path = paths[cut.Id];
                if (cut.Reverse)
                    path.Reverse();
                ordered.Add(path);
            }
            drawing.OrderManual(ordered);
        }
    }
}
