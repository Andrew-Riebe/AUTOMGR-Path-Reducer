using System.Collections.Generic;
using ACAMNESTLib;
using AlphaCAMMill;
using AcamPath = AlphaCAMMill.Path;

namespace PathReducer.Acam
{
    /// <summary>One nested sheet: its outline and the toolpaths cut on it.</summary>
    internal sealed class SheetData
    {
        public int Index { get; set; }
        public AcamPath Outline { get; set; }
        public Paths Toolpaths { get; set; }
    }

    internal static class NestSheetReader
    {
        /// <summary>The sheets of the current nest. Everything returned is released with <paramref name="scope"/>.</summary>
        public static IReadOnlyList<NestSheet> GetSheets(App app, ComScope scope)
        {
            var result = new List<NestSheet>();
            Nesting nesting = scope.Add(app.Nesting as Nesting);
            NestInformation info = scope.Add(nesting?.GetNestInformation());
            NestSheets sheets = scope.Add(info?.Sheets);
            if (sheets == null)
                return result;

            for (int i = 1; i <= sheets.Count; i++)
                result.Add(scope.Add(sheets.Item(i)));
            return result;
        }

        /// <summary>
        /// The sheet's outline and its toolpaths. Anything on the sheet that isn't a toolpath (the nested
        /// parts) is taken out of the returned collection. Returns null when the sheet has no outline or
        /// no collection of paths.
        /// </summary>
        public static SheetData ReadToolpaths(NestSheet sheet, int index, ComScope scope)
        {
            AcamPath outline = scope.Add(sheet?.Path as AcamPath);
            Paths paths = scope.Add(sheet?.Paths as Paths);
            if (outline == null || paths == null)
                return null;

            for (int i = paths.Count; i >= 1; i--)
            {
                AcamPath path = scope.Add(paths.Item(i));
                if (!path.IsToolPath)
                    paths.Remove(path);
            }
            return new SheetData { Index = index, Outline = outline, Toolpaths = paths };
        }
    }
}
