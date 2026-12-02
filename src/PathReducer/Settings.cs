// The extension's settings rows: what Initialise adds and SetProcessingData reads.
// No ALPHACAM types here, so tests\PathReducer.Tests can test it.
using System;

namespace PathReducer
{
    public static class Settings
    {
        /// <summary>Stored by Automation Manager with the rows. Raise it when you add, remove or change a row.</summary>
        public const int ExtensionVersion = 1;

        public const string EnabledCaption = "Enabled";
        public const string EnabledDescription = "Run Path Reducer for jobs processed with this configuration setting";
        /// <summary>Unique key Automation Manager stores the value under. Never change it: saved settings would be lost.</summary>
        public const string EnabledKey = "PathReducerEnabled";
        public const bool EnabledDefault = true;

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
    }
}
