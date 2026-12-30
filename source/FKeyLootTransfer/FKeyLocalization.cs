using System;
using System.Globalization;
using EFT;

namespace FKeyLootTransfer
{
    /// <summary>
    /// One client supports both languages. In-raid warnings follow EFT's
    /// selected localization; non-Chinese languages fall back to English.
    /// </summary>
    internal static class FKeyLocalization
    {
        internal static bool IsChinese
        {
            get
            {
                try
                {
                    LocalizationManager manager = LocalizationManager.Instance;
                    string culture = manager != null ? manager.Culture : null;
                    if (!string.IsNullOrWhiteSpace(culture))
                    {
                        return LooksChinese(culture);
                    }
                }
                catch
                {
                    // The localization manager may not exist during early plugin loading.
                }

                CultureInfo ui = CultureInfo.CurrentUICulture;
                return LooksChinese(ui.Name) || LooksChinese(ui.TwoLetterISOLanguageName);
            }
        }

        private static bool LooksChinese(string culture)
        {
            if (string.IsNullOrWhiteSpace(culture))
            {
                return false;
            }

            string normalized = culture.Trim().ToLowerInvariant();
            return normalized == "ch"
                || normalized == "cn"
                || normalized == "chs"
                || normalized.StartsWith("ch-", StringComparison.Ordinal)
                || normalized.StartsWith("zh", StringComparison.Ordinal)
                || normalized.Contains("chinese")
                || normalized.Contains("中文");
        }

        internal static string T(string chinese, string english)
        {
            return IsChinese ? chinese : english;
        }
    }
}
