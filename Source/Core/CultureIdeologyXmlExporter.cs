using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // This is an export and eligibility model; loading defs and persisting history
    // remain the responsibility of the game integration layer.
    public sealed class CultureIdeologyEligibility
    {
        public bool IdeologyEnabled { get; private set; }
        public bool CanUseIdeologyContent { get { return IdeologyEnabled; } }
        public bool UseFallback { get { return !IdeologyEnabled; } }
        public ReadOnlyCollection<string> PreservedHistory { get; private set; }
        internal CultureIdeologyEligibility(bool enabled, List<string> history)
        { IdeologyEnabled = enabled; PreservedHistory = history.AsReadOnly(); }
    }

    public static class CultureIdeologyXmlExporter
    {
        private static readonly string[] Ids = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Coalition", "Preservation" };
        private static string Name(int index, bool japanese)
        {
            if (index < 6) return CanonicalCultureNames.Get(Ids[index].ToLowerInvariant(), japanese);
            return index == 6 ? (japanese ? "連合" : "Coalition") : (japanese ? "継承の保全" : "Preservation");
        }
        private sealed class Utf8StringWriter : StringWriter
        { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }

        // Never mutate or discard history when the expansion is unavailable.
        public static CultureIdeologyEligibility Evaluate(IEnumerable<SupportedDlcKind> activeDlcs, IEnumerable<string> history)
        {
            bool enabled = false;
            if (activeDlcs != null) foreach (SupportedDlcKind dlc in activeDlcs)
            {
                if (!Enum.IsDefined(typeof(SupportedDlcKind), dlc)) throw new ArgumentException("Unsupported DLC.", "activeDlcs");
                if (dlc == SupportedDlcKind.Ideology) enabled = true;
            }
            List<string> copy = new List<string>();
            if (history != null) foreach (string entry in history)
            { if (entry == null) throw new ArgumentException("Null history entry.", "history"); copy.Add(entry); }
            return new CultureIdeologyEligibility(enabled, copy);
        }

        private static string Meme(int i) { return "INH_Meme_" + Ids[i]; }
        private static string Ritual(int i) { return "INH_Ritual_" + Ids[i]; }
        private static string Description(int i, bool japanese)
        { return japanese ? Name(i, true) + "の伝統を分かち合い、次の世代へ伝える。" : "Share the traditions of " + Name(i, false) + " and pass them to the next generation."; }
        private static string RitualDescription(int i, bool japanese)
        { return japanese ? Name(i, true) + "の伝統を祝う集い。" : "A gathering celebrating the traditions of " + Name(i, false) + "."; }
        private static XmlWriter Writer(StringWriter output)
        { return XmlWriter.Create(output, new XmlWriterSettings { Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace, Encoding = new UTF8Encoding(false) }); }

        public static string ExportDefsXml()
        {
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Defs");
                    w.WriteStartElement("MemeGroupDef"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Ideology");
                    w.WriteElementString("defName", "INH_CultureMemes"); w.WriteElementString("label", "cultural traditions"); w.WriteEndElement();
                    w.WriteStartElement("IssueDef"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Ideology");
                    w.WriteElementString("defName", "INH_FestivalIssue"); w.WriteElementString("label", "cultural festivals"); w.WriteElementString("iconPath", "UI/Issues/Charity"); w.WriteEndElement();
                    w.WriteStartElement("PreceptDef"); w.WriteAttributeString("Name", "INH_FestivalPreceptBase"); w.WriteAttributeString("Abstract", "True"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Ideology");
                    w.WriteElementString("issue", "INH_FestivalIssue"); w.WriteElementString("impact", "Medium");
                    w.WriteElementString("iconPath", "UI/Icons/Rituals/RitualFestival"); w.WriteElementString("preceptClass", "Precept_Ritual");
                    w.WriteElementString("ritualPatternBase", "CelebrationPartyChat"); w.WriteElementString("allowDuplicates", "true");
                    w.WriteElementString("countsTowardsPreceptLimit", "false"); w.WriteElementString("ignoreLimitsInEditMode", "true");
                    w.WriteElementString("receivesExpectationsQualityOffset", "true"); w.WriteEndElement();
                    for (int i = 0; i < Ids.Length; i++)
                    {
                        string enLower = Name(i, false).ToLowerInvariant();
                        w.WriteStartElement("MemeDef");
                        w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Ideology");
                        w.WriteElementString("defName", Meme(i)); w.WriteElementString("label", Name(i, false));
                        w.WriteElementString("description", Description(i, false));
                        w.WriteElementString("iconPath", "UI/Memes/Collectivist"); w.WriteElementString("groupDef", "INH_CultureMemes");
                        w.WriteElementString("impact", "1");
                        w.WriteStartElement("generalRules"); w.WriteStartElement("rulesStrings");
                        w.WriteElementString("li", "memeAdjective->" + enLower);
                        w.WriteElementString("li", "memeCreed->order");
                        w.WriteElementString("li", "memeConcept->" + enLower);
                        w.WriteElementString("li", "memeLeaderNoun->steward");
                        w.WriteElementString("li", "memeMoralist->keeper");
                        w.WriteElementString("li", "memeHyphenPrefix->" + enLower);
                        w.WriteEndElement(); w.WriteEndElement();
                        w.WriteEndElement();
                    }
                    for (int i = 0; i < Ids.Length; i++)
                    {
                        w.WriteStartElement("PreceptDef"); w.WriteAttributeString("ParentName", "INH_FestivalPreceptBase"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Ideology");
                        w.WriteElementString("defName", Ritual(i)); w.WriteElementString("label", Name(i, false) + " festival");
                        w.WriteElementString("description", RitualDescription(i, false));
                        w.WriteElementString("issue", "INH_FestivalIssue");
                        w.WriteElementString("allowOptionalRitualObligations", "true");
                        w.WriteStartElement("associatedMemes"); w.WriteElementString("li", Meme(i)); w.WriteEndElement();
                        w.WriteEndElement();
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        // Keyed strings are for code/UI callers; DefInjected strings translate defs.
        public static string ExportKeyedXml(bool japanese)
        {
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    for (int i = 0; i < Ids.Length; i++)
                    {
                        w.WriteElementString(Meme(i) + "_Label", Name(i, japanese));
                        w.WriteElementString(Meme(i) + "_Description", Description(i, japanese));
                        w.WriteElementString(Ritual(i) + "_Label", Name(i, japanese) + (japanese ? "の祭り" : " festival"));
                        w.WriteElementString(Ritual(i) + "_Description", RitualDescription(i, japanese));
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportDefInjectedXml(bool japanese, bool memes)
        {
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    for (int i = 0; i < Ids.Length; i++)
                    {
                        string id = memes ? Meme(i) : Ritual(i);
                        string label = memes ? Name(i, japanese) : Name(i, japanese) + (japanese ? "の祭り" : " festival");
                        w.WriteElementString(id + ".label", label);
                        w.WriteElementString(id + ".description", memes ? Description(i, japanese) : RitualDescription(i, japanese));
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        private static XmlDocument Parse(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }
        // Compare to the exact generated contract, detecting altered fields,
        // duplicate keys, missing references and unexpected nodes as well as DTDs.
        public static void ValidateExport(string defs, string english, string japanese)
        {
            if (Parse(defs).OuterXml != Parse(ExportDefsXml()).OuterXml ||
                Parse(english).OuterXml != Parse(ExportKeyedXml(false)).OuterXml ||
                Parse(japanese).OuterXml != Parse(ExportKeyedXml(true)).OuterXml)
                throw new InvalidDataException("Ideology export does not match the catalog contract.");
        }
        public static void ValidateDefInjectedXml(string xml, bool japanese, bool memes)
        {
            if (Parse(xml).OuterXml != Parse(ExportDefInjectedXml(japanese, memes)).OuterXml)
                throw new InvalidDataException("DefInjected export does not match the catalog contract.");
        }
        public static string ComputeDigest()
        {
            string[] parts = { ExportDefsXml(), ExportKeyedXml(false), ExportKeyedXml(true), ExportDefInjectedXml(false, true), ExportDefInjectedXml(true, true), ExportDefInjectedXml(false, false), ExportDefInjectedXml(true, false) };
            using (MemoryStream stream = new MemoryStream())
            {
                using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true)) foreach (string part in parts) writer.Write(part);
                using (SHA256 sha = SHA256.Create())
                {
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte b in sha.ComputeHash(stream.ToArray())) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
    }
}
