using System;
using Verse;
using Inheritance.Core;

namespace Inheritance.World
{
    internal static class ReviewedContent
    {
        internal static bool Japanese { get { return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese; } }

        // Resolve on display, so old saves and archived issues follow the active language.
        internal static string Lore(string category, int index, string heading)
        {
            int slot = (index % 50 + 50) % 50 + 1;
            string body = Text("INH_Lore300_" + category + "_" +
                slot.ToString("000", System.Globalization.CultureInfo.InvariantCulture));
            return body.Length == 0 ? "" : heading + "\n" + body;
        }

        internal static string Text(string key, string fallback = "")
        {
            TaggedString value;
            if (string.IsNullOrEmpty(key) || LanguageDatabase.activeLanguage == null ||
                !Translator.TryTranslate(key, out value)) return fallback;
            string result = value.ToString();
            return string.IsNullOrWhiteSpace(result) ? fallback : result;
        }
    }
}
