using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum SettingsLanguage { Auto, Japanese, English }
    public enum EventPacingMode { Slow, Normal, Fast }

    // This switch only authorizes creation. It must never gate ongoing work,
    // pending recovery, rescue, or return.
    public sealed class ModSettingsContractModel
    {
        public const int MaxCooldownTicks = 600000;
        public bool EnableNewDelegatedLifeStarts { get; private set; }
        public int AlertAggregationCooldownTicks { get; private set; }
        public int SpentWitnessRetirementBatchCap { get; private set; }
        public SettingsLanguage LanguageOverride { get; private set; }
        public EventPacingMode EventPacing { get; private set; }
        public bool PauseOnStarvationDanger { get; private set; }
        public static ModSettingsContractModel Default { get { return new ModSettingsContractModel(true, 2500, 32, SettingsLanguage.Auto, EventPacingMode.Normal, false); } }
        public ModSettingsContractModel(bool starts, int cooldown, int cap, SettingsLanguage language, EventPacingMode pacing, bool pause)
        {
            if (cooldown < 0 || cooldown > MaxCooldownTicks) throw new ArgumentOutOfRangeException("cooldown");
            if (cap < 1 || cap > 128) throw new ArgumentOutOfRangeException("cap");
            if (!Enum.IsDefined(typeof(SettingsLanguage), language)) throw new ArgumentOutOfRangeException("language");
            if (!Enum.IsDefined(typeof(EventPacingMode), pacing)) throw new ArgumentOutOfRangeException("pacing");
            EnableNewDelegatedLifeStarts = starts; AlertAggregationCooldownTicks = cooldown;
            SpentWitnessRetirementBatchCap = cap; LanguageOverride = language; EventPacing = pacing; PauseOnStarvationDanger = pause;
        }
        public bool CanStartNewDelegatedLife { get { return EnableNewDelegatedLifeStarts; } }
        public string StateDigest { get { return ModSettingsXmlCodec.StateDigest(this); } }
    }

    public static class ModSettingsLabels
    {
        public static string Label(string key, bool japanese) { return Text(key, japanese, false); }
        public static string Tooltip(string key, bool japanese) { return Text(key, japanese, true); }
        private static string Text(string key, bool ja, bool tip)
        {
            switch (key)
            {
                case "starts": return tip ? (ja ? "新規開始のみを制御します。進行中の生活、復旧、救助、帰還は停止しません。" : "Controls new starts only. Active lives, recovery, rescue, and return continue.") : (ja ? "委任生活の新規開始" : "Allow new delegated life starts");
                case "cooldown": return tip ? (ja ? "同じ警報の集約間隔（tick）。0は待機なし。" : "Aggregation cooldown in ticks; 0 means no wait.") : (ja ? "警報の集約間隔（tick）" : "Alert aggregation cooldown (ticks)");
                case "cap": return tip ? (ja ? "一度に退役処理する使用済み証跡の上限（1～128）。" : "Maximum spent witnesses retired per batch (1–128).") : (ja ? "証跡の退役バッチ上限" : "Spent-witness retirement batch cap");
                case "language": return tip ? (ja ? "自動はゲームの言語に従います。" : "Auto follows the game language.") : (ja ? "表示言語" : "UI language");
                case "pacing": return tip ? (ja ? "イベントの進行速度を選択します。" : "Select the event pacing mode.") : (ja ? "イベント進行速度" : "Event pacing");
                case "pause": return tip ? (ja ? "飢餓の危険時に一時停止します。" : "Pause when starvation danger is detected.") : (ja ? "飢餓の危険時に一時停止" : "Pause on starvation danger");
                case "Auto": return ja ? "自動" : "Auto";
                case "Japanese": return ja ? "日本語" : "Japanese";
                case "English": return ja ? "英語" : "English";
                case "Slow": return ja ? "遅い" : "Slow";
                case "Normal": return ja ? "標準" : "Normal";
                case "Fast": return ja ? "速い" : "Fast";
                default: throw new ArgumentException("Unknown settings label.", "key");
            }
        }
    }

    public static class ModSettingsXmlCodec
    {
        private static readonly string[] Names = { "version", "starts", "cooldown", "cap", "language", "pacing", "pause", "digest" };
        private static string Canonical(ModSettingsContractModel s)
        {
            if (s == null) throw new ArgumentNullException("s");
            return "1|" + (s.EnableNewDelegatedLifeStarts ? "true" : "false") + "|" + s.AlertAggregationCooldownTicks.ToString(CultureInfo.InvariantCulture) + "|" + s.SpentWitnessRetirementBatchCap.ToString(CultureInfo.InvariantCulture) + "|" + s.LanguageOverride.ToString() + "|" + s.EventPacing.ToString() + "|" + (s.PauseOnStarvationDanger ? "true" : "false");
        }
        public static string StateDigest(ModSettingsContractModel s)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Canonical(s)));
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public static string Encode(ModSettingsContractModel s)
        {
            string[] parts = Canonical(s).Split('|');
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true }))
            {
                w.WriteStartElement("ModSettings");
                for (int i = 0; i < parts.Length; i++) w.WriteAttributeString(Names[i], parts[i]);
                w.WriteAttributeString("digest", StateDigest(s)); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static ModSettingsContractModel Decode(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings options = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4096 };
            using (XmlReader r = XmlReader.Create(new StringReader(xml), options)) doc.Load(r);
            XmlElement e = doc.DocumentElement;
            if (e == null || e.Name != "ModSettings" || e.NamespaceURI.Length != 0 || e.Attributes.Count != Names.Length || e.HasChildNodes || doc.ChildNodes.Count != 1) throw new FormatException("Invalid settings document.");
            foreach (string name in Names) if (!e.HasAttribute(name)) throw new FormatException("Missing settings attribute: " + name);
            if (e.GetAttribute("version") != "1") throw new FormatException("Unsupported settings version.");
            string starts = e.GetAttribute("starts"), pause = e.GetAttribute("pause");
            if ((starts != "true" && starts != "false") || (pause != "true" && pause != "false")) throw new FormatException("Invalid boolean.");
            int cooldown, cap;
            if (!Int32.TryParse(e.GetAttribute("cooldown"), NumberStyles.None, CultureInfo.InvariantCulture, out cooldown) || !Int32.TryParse(e.GetAttribute("cap"), NumberStyles.None, CultureInfo.InvariantCulture, out cap) || cooldown.ToString(CultureInfo.InvariantCulture) != e.GetAttribute("cooldown") || cap.ToString(CultureInfo.InvariantCulture) != e.GetAttribute("cap")) throw new FormatException("Invalid number.");
            SettingsLanguage language; EventPacingMode pacing;
            if (!Enum.TryParse<SettingsLanguage>(e.GetAttribute("language"), false, out language) || language.ToString() != e.GetAttribute("language") || !Enum.TryParse<EventPacingMode>(e.GetAttribute("pacing"), false, out pacing) || pacing.ToString() != e.GetAttribute("pacing")) throw new FormatException("Invalid enum.");
            ModSettingsContractModel s = new ModSettingsContractModel(starts == "true", cooldown, cap, language, pacing, pause == "true");
            if (!String.Equals(e.GetAttribute("digest"), StateDigest(s), StringComparison.Ordinal)) throw new FormatException("Settings digest mismatch.");
            return s;
        }
    }
}
