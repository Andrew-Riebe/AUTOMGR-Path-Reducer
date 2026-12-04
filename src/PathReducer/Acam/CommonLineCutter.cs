// "Common Line Cutting" optimisation: runs ALPHACAM's common line cutting macro on the nest, then cleans up
// the result: toolpaths are broken where they leave the sheet and everything outside the sheet is deleted.
using System;
using System.Collections.Generic;
using ACAMNESTLib;
using AlphaCAMMill;
using PathReducer.Geometry;
using AcamPath = AlphaCAMMill.Path;

namespace PathReducer.Acam
{
    internal sealed class CommonLineCutter
    {
        /// <summary>ALPHACAM macro (VBA project.module.sub) that merges coincident cuts. Installed separately.</summary>
        internal const string MacroName = "CommonLineCut.Events.CommonLineCut";

        /// <summary>Coordinates are rounded to this many decimals before they are compared with the sheet edge.</summary>
        const int Decimals = 5;

        readonly App _app;
        readonly double _tolerance;
        readonly IProblemReporter _reporter;

        public CommonLineCutter(App app, double tolerance, IProblemReporter reporter)
        {
            _app = app;
            _tolerance = tolerance;
            _reporter = reporter;
        }

        public void Run()
        {
            try
            {
                _app.Run(MacroName);
            }
            catch (Exception ex)
            {
                // Keep going: the toolpaths outside the sheet still have to go.
                _reporter.Report($"Failed to run the common line cutting macro '{MacroName}': {ex.Message}");
            }

            RemoveToolpathsOutsideSheets();
        }

        void RemoveToolpathsOutsideSheets()
        {
            using (var scope = new ComScope())
            {
                IReadOnlyList<NestSheet> sheets = NestSheetReader.GetSheets(_app, scope);
                if (sheets.Count == 0)
                    return;

                for (int i = 0; i < sheets.Count; i++)
                {
                    SheetData sheet = NestSheetReader.ReadToolpaths(sheets[i], i + 1, scope);
                    if (sheet == null || sheet.Toolpaths.Count == 0)
                    {
                        _reporter.Report($"Common line cutting: could not find the sheet outline or toolpaths of sheet {i + 1}.");
                        continue;
                    }

                    RectangleProperties rectProperties = scope.Add(sheet.Outline.GetRectangleProperties());
                    if (rectProperties == null)
                    {
                        _reporter.Report($"Common line cutting: sheet {i + 1} has no rectangle properties.");
                        continue;
                    }

                    Rect2D rect = rectProperties.ToRect();
                    BreakAtSheetEdge(rect, sheet.Toolpaths, scope);
                    RemoveOutsideSheet(sheet.Outline, rect, sheet.Toolpaths, scope);
                }

                // Make sure all operations are in the nested sheet.
                scope.Add(_app.ActiveDrawing).OrderToolPathsInNestedSheets();
            }
        }

        /// <summary>Breaks every toolpath at each element start that is not strictly inside the sheet.</summary>
        void BreakAtSheetEdge(Rect2D rect, Paths toolpaths, ComScope scope)
        {
            for (int i = toolpaths.Count; i >= 1; i--)
            {
                AcamPath path = scope.Add(toolpaths.Item(i));
                path.DeleteRapids(true, true);

                Elements elements = scope.Add(path.Elements);
                for (int j = elements.Count; j >= 1; j--)
                {
                    Element element = scope.Add(elements.Item(j));
                    if (element.IsRapid)
                        continue;

                    var start = new Point2D(Math.Round(element.StartXG, Decimals), Math.Round(element.StartYG, Decimals));
                    BreakAt(rect, start, element, path, toolpaths);
                }
            }
        }

        void BreakAt(Rect2D rect, Point2D point, Element element, AcamPath path, Paths toolpaths)
        {
            if (rect.ContainsStrictly(point))
                return;

            try
            {
                AcamPath newPath = path.BreakAtPoint(point.X, point.Y);
                // ALPHACAM can fail to break at a point: try the element instead.
                if (newPath == null)
                    newPath = path.BreakAtElement(element);
                if (newPath != null)
                    toolpaths.Add(newPath);
            }
            catch (Exception ex)
            {
                _reporter.Report($"Common line cutting: failed to break a path at {point}: {ex.Message}");
            }
        }

        /// <summary>Deletes the toolpaths that are not inside or crossing the sheet, or have no point on it.</summary>
        void RemoveOutsideSheet(AcamPath outline, Rect2D rect, Paths toolpaths, ComScope scope)
        {
            Paths insideOrIntersecting = scope.Add(outline.GetInsideOrIntersecting(toolpaths, 0));

            for (int i = toolpaths.Count; i >= 1; i--)
            {
                AcamPath path = scope.Add(toolpaths.Item(i));
                if (!Contains(insideOrIntersecting, path, scope) || !IsOnSheet(rect, path, scope))
                {
                    toolpaths.Remove(path);
                    path.Delete();
                }
                else
                {
                    insideOrIntersecting.Remove(path);
                }
            }
        }

        static bool Contains(Paths collection, AcamPath path, ComScope scope)
        {
            for (int i = collection.Count; i >= 1; i--)
            {
                if (path.IsSame(scope.Add(collection.Item(i))))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// True when the path has a point on the sheet (at least <see cref="_tolerance"/> from its edge):
        /// an element end, the start of the first element, or the middle of an element (for a cut that
        /// runs across the whole sheet, or an arc that starts and ends outside it).
        /// </summary>
        bool IsOnSheet(Rect2D rect, AcamPath path, ComScope scope)
        {
            path.DeleteRapids(true, true);
            Elements elements = scope.Add(path.Elements);

            for (int i = elements.Count; i >= 1; i--)
            {
                Element element = scope.Add(elements.Item(i));
                if (element.IsRapid)
                    continue;

                if (IsInside(rect, element.EndXG, element.EndYG))
                    return true;

                // Elements are walked backwards, so the start of the first one is not an end of another.
                if (i == 1 && IsInside(rect, element.StartXG, element.StartYG))
                    return true;

                element.PointAtFractG(0.5, out double midX, out double midY, out _);
                if (IsInside(rect, midX, midY))
                    return true;
            }
            return false;
        }

        bool IsInside(Rect2D rect, double x, double y) =>
            rect.ContainsInset(new Point2D(Math.Round(x, Decimals), Math.Round(y, Decimals)), _tolerance);
    }
}
