// The extension's settings rows: what Initialise adds and SetProcessingData reads.
// No ALPHACAM types here, so tests\PathReducer.Tests can test it.
using System;
using System.Globalization;
using PathReducer.Geometry;

namespace PathReducer
{
    /// <summary>The kind of cutting optimisation to run after a material is nested.</summary>
    public enum OptimisationMode
    {
        /// <summary>Leave the toolpaths alone.</summary>
        None,
        /// <summary>Run ALPHACAM's common line cutting macro, then remove toolpaths outside the sheet.</summary>
        CommonLineCutting,
        /// <summary>Explode, de-duplicate and re-join the cuts into long straight lines, then order them.</summary>
        Linear,
    }

    /// <summary>The values of the settings rows for the job being processed.</summary>
    public sealed class OptimisationOptions
    {
        public OptimisationMode Mode { get; set; } = Settings.ModeDefault;
        public double Tolerance { get; set; } = Settings.ToleranceDefault;
        /// <summary>Output the nested reports before the toolpaths are changed.</summary>
        public bool GenerateReports { get; set; } = Settings.GenerateReportsDefault;
    }

    public static class Settings
    {
        /// <summary>Stored by Automation Manager with the rows. Raise it when you add, remove or change a row.</summary>
        public const int ExtensionVersion = 1;

        // Never change a key or a caption's meaning: saved settings would be lost. Rows are matched by Caption.
        public const string ToleranceCaption = "Tolerance";
        public const string ToleranceDescription = "Tolerance for joining and comparing points";
        public const string ToleranceKey = "PathReducerToleranceKey";
        public const double ToleranceDefault = GeometryMath.DefaultTolerance;

        public const string GenerateReportsCaption = "Generate Reports (pre-optimisation)";
        public const string GenerateReportsDescription = "Select to generate reports before performing cutting optimisation";
        public const string GenerateReportsKey = "PathReducerGenerateReportsKey";
        public const bool GenerateReportsDefault = false;

        public const string ModeCaption = "Optimisation Type";
        public const string ModeDescription = "Select type of cutting optimisation to perform";
        public const string ModeKey = "PathReducerOptimisationTypeKey";
        public const OptimisationMode ModeDefault = OptimisationMode.None;

        /// <summary>What the user picks in the list, in the order the list shows it.</summary>
        public const string ModeNoneText = "None";
        public const string ModeCommonLineCuttingText = "Common Line Cutting";
        public const string ModeLinearText = "Linear";
        /// <summary>The CustomList row's choices, separated by semicolons.</summary>
        public const string ModeListItems = ModeNoneText + ";" + ModeCommonLineCuttingText + ";" + ModeLinearText;

        /// <summary>The ALPHACAM license option that switches this extension on (access code, name).</summary>
        public const int LicenseAccessCode = 387;
        public const string LicenseName = "captiveaire";

        /// <summary>
        /// Reads a yes/no row's UserValue. Automation Manager stores it as text, so accept the usual
        /// spellings; anything else (or nothing) gives <paramref name="fallback"/>.
        /// </summary>
        public static bool ParseBoolean(string value, bool fallback)
        {
            switch (value?.Trim().ToLowerInvariant())
            {
                case "true": case "yes": case "1": case "-1": return true;
                case "false": case "no": case "0": return false;
                default: return fallback;
            }
        }

        /// <summary>Reads the Optimisation Type list's UserValue (case-insensitive).</summary>
        public static OptimisationMode ParseMode(string value, OptimisationMode fallback)
        {
            switch (value?.Trim().ToLowerInvariant())
            {
                case "none": return OptimisationMode.None;
                case "common line cutting": return OptimisationMode.CommonLineCutting;
                case "linear": return OptimisationMode.Linear;
                default: return fallback;
            }
        }

        /// <summary>
        /// Reads the Tolerance row's UserValue. It is text in the user's culture or the invariant one;
        /// zero, negative, infinite or unreadable values give <paramref name="fallback"/>.
        /// </summary>
        public static double ParseTolerance(string value, double fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
                return fallback;
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result)
                && !double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out result))
                return fallback;
            return result > 0 && !double.IsInfinity(result) ? result : fallback;
        }

        /// <summary>Applies one row's UserValue to <paramref name="options"/>. Unknown captions are ignored.</summary>
        public static void Apply(OptimisationOptions options, string caption, string userValue)
        {
            switch (caption)
            {
                case ToleranceCaption: options.Tolerance = ParseTolerance(userValue, ToleranceDefault); break;
                case GenerateReportsCaption: options.GenerateReports = ParseBoolean(userValue, GenerateReportsDefault); break;
                case ModeCaption: options.Mode = ParseMode(userValue, ModeDefault); break;
            }
        }
    }
}
