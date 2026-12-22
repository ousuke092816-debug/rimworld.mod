using System;
using System.Xml;

namespace Inheritance.World
{
    internal static class SavedPlayerText
    {
        internal static void Verify(string value)
        {
            if (value != null) XmlConvert.VerifyXmlChars(value);
        }

        private static bool Valid(string value)
        {
            try { Verify(value); return true; }
            catch (XmlException) { return false; }
        }

        // Called only after verifying the entire string, including the discarded suffix.
        private static string Prefix(string value, int limit)
        {
            if (value.Length <= limit) return value;
            int end = limit;
            if (end > 0 && Char.IsHighSurrogate(value[end - 1])) end--;
            return value.Substring(0, end);
        }

        // Keep invalid drafts editable. Commit will refuse them without reporting success.
        internal static string Draft(string previous, string value, int limit)
        {
            if (value == null || value == previous) return previous;
            if (!Valid(value)) return value;
            return Prefix(value.TrimStart(), limit);
        }

        internal static bool TryRequired(string input, int limit, out string result)
        {
            result = String.Empty;
            if (input == null || !Valid(input)) return false;
            result = Prefix(input.Trim(), limit).TrimEnd();
            return result.Length != 0;
        }

        internal static bool TryOptional(string input, string previous, int limit, out string result)
        {
            result = previous;
            if (input == null || input == previous) return Valid(previous);
            if (input.Length == 0 && String.IsNullOrEmpty(previous)) return true;
            return TryRequired(input, limit, out result);
        }
    }
}
