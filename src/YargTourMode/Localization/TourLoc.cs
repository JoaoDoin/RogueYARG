using System;
using YARG.Localization;
using YargTourMode.Domain.Localization;

namespace YargTourMode.Localization
{
    /// <summary>
    /// Resolves localized strings dynamically from YARG's active CultureCode (PT-BR or EN fallback).
    /// </summary>
    public static class TourLoc
    {
        public static bool IsPortuguese
        {
            get
            {
                try
                {
                    string code = LocalizationManager.CultureCode;
                    return !string.IsNullOrEmpty(code) &&
                           code.StartsWith("pt", StringComparison.OrdinalIgnoreCase);
                }
                catch
                {
                    return false;
                }
            }
        }

        public static string Get(string key)
        {
            return TourLocTable.Get(key, IsPortuguese);
        }

        public static string Format(string key, params object[] args)
        {
            string template = Get(key);
            if (args == null || args.Length == 0) return template;
            try
            {
                return string.Format(template, args);
            }
            catch
            {
                return template;
            }
        }
    }
}
