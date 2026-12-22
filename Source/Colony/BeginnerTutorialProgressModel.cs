using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum BeginnerTutorialStep
    {
        InspectFrozenCustody, ObserveRationShortage, ExecuteFirstPersonalResupply,
        ResumeHeldMaintenance, ScheduleDelegatedLifeStart, VerifyAlternateRescueEligibility,
        VisitAlliedCityDistrict
    }

    public sealed class BeginnerTutorialCard
    {
        public BeginnerTutorialStep Step { get; private set; }
        public string CurrentMode { get; private set; }
        public string WhyItMatters { get; private set; }
        public string NextClick { get; private set; }
        internal BeginnerTutorialCard(BeginnerTutorialStep step, string mode, string why, string next)
        { Step = step; CurrentMode = mode; WhyItMatters = why; NextClick = next; }
    }

    // Presentation-only state: no dependency on, or authority over, gameplay or recovery.
    public sealed class BeginnerTutorialProgressModel
    {
        private readonly List<string> causes = new List<string>();
        public bool Enabled { get; private set; }
        public int CompletedCount { get { return causes.Count; } }
        public bool IsComplete { get { return causes.Count == 7; } }
        public BeginnerTutorialStep? CurrentStep { get { return IsComplete ? (BeginnerTutorialStep?)null : (BeginnerTutorialStep)causes.Count; } }
        public ReadOnlyCollection<string> CompletionCauseKeys { get { return causes.AsReadOnly(); } }
        public BeginnerTutorialProgressModel() { Enabled = true; }
        public void Dismiss() { Enabled = false; }
        public void Reenable() { Enabled = true; }

        // Replaying the same step and key is a no-op; a key cannot identify two actions.
        // Dismissal affects presentation only; explicit completions may still be recorded.
        public bool CompleteStep(BeginnerTutorialStep step, string causeKey)
        {
            int index = (int)step;
            if (index < 0 || index >= 7) throw new ArgumentOutOfRangeException("step");
            ValidateKey(causeKey);
            int existing = causes.IndexOf(causeKey);
            if (existing >= 0)
            {
                if (existing != index) throw new InvalidOperationException("Cause key belongs to another step.");
                return false;
            }
            if (index != causes.Count) throw new InvalidOperationException("Only the current step can be completed.");
            causes.Add(causeKey);
            return true;
        }

        internal static void ValidateKey(string key)
        {
            if (String.IsNullOrWhiteSpace(key) || key.Length > 256 || key != key.Trim()) throw new ArgumentException("Invalid cause key.", "causeKey");
            foreach (char c in key) if (Char.IsControl(c)) throw new ArgumentException("Invalid cause key.", "causeKey");
            XmlConvert.VerifyXmlChars(key);
        }

        public BeginnerTutorialCard GetCurrentCard(string language)
        {
            if (language != "en" && language != "ja") throw new ArgumentException("Language must be en or ja.", "language");
            return !Enabled || IsComplete ? null : GetStepCard((BeginnerTutorialStep)causes.Count, language);
        }

        public static BeginnerTutorialCard GetStepCard(BeginnerTutorialStep step, string language)
        {
            int i = (int)step;
            if (i < 0 || i >= 7) throw new ArgumentOutOfRangeException("step");
            if (language != "en" && language != "ja") throw new ArgumentException("Language must be en or ja.", "language");
            string[,] en = {
                { "Frozen custody", "A stored resident remains in custody; this is not a running delegated life.", "Open delegated custody and inspect the resident and site." },
                { "Food accounting", "A ration shortage can hold maintenance; accounting alone does not simulate life.", "Check the resident's food and the reason maintenance is held." },
                { "Personal resupply", "Food must come from the same stopped original caravan at the site and reach the resident's inventory.", "Resolve any pending food operation first, then select eligible unreserved food and resupply the resident." },
                { "Held maintenance", "Resupplying does not automatically resume held maintenance.", "Review the hold and explicitly resume maintenance when ready." },
                { "Delegated life", "Scheduling life is separate from food accounting; it begins at the next day's boundary.", "Review supported conditions and schedule the resident's life start." },
                { "Rescue handover", "An alternate rescue caravan must already exist, belong to the player, be stopped at the same site, and have suitable people, capacity and protection.", "Check the rescue caravan's eligibility and resolve any pending operation before handover." },
                { "Allied city", "A district visit is a separate action from custody and rescue.", "Open an allied city and review the available district visit." }
            };
            string[,] ja = {
                { "凍結保管", "保管中の住民は凍結状態です。生活委任はまだ始まっていません。", "委任保管画面を開き、住民と拠点を確認します。" },
                { "食料会計", "食料不足で維持費が保留されることがあります。会計だけでは生活は進みません。", "住民の食料と維持費の保留理由を確認します。" },
                { "個人への補給", "同じ地点で停止中の元隊列から、住民の持ち物へ実際に食料を移します。", "未完了の食品操作を先に復旧し、予約されていない対応食品を選んで補給します。" },
                { "保留中の維持費", "補給しても保留中の維持費は自動では再開しません。", "保留理由を確認し、準備ができたら維持費を明示的に再開します。" },
                { "委任生活", "生活開始は食料会計とは別の操作で、翌日の境界に予約します。", "対応条件を確認し、住民の生活開始を予約します。" },
                { "救援引渡し", "代替隊列は既存の自軍隊列で、同じ地点に停止し、人員・積載・護衛が適格である必要があります。", "救援隊列の条件を確認し、未完了操作を復旧してから引渡しを確認します。" },
                { "同盟都市", "地区訪問は保管や救援とは別の操作です。", "同盟都市を開き、利用できる地区訪問を確認します。" }
            };
            string[,] cards = language == "en" ? en : ja;
            return new BeginnerTutorialCard(step, cards[i, 0], cards[i, 1], cards[i, 2]);
        }
    }

    public static class BeginnerTutorialXmlCodec
    {
        // Digest covers version, enabled flag, ordered step names and length-framed UTF-8 keys.
        // It detects corruption, not deliberate tampering by someone who can recompute it.
        public static string StateDigest(BeginnerTutorialProgressModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (MemoryStream data = new MemoryStream())
            {
                using (BinaryWriter writer = new BinaryWriter(data, Encoding.UTF8, true))
                {
                    writer.Write("BeginnerTutorial:1"); writer.Write(model.Enabled); writer.Write(model.CompletedCount);
                    for (int i = 0; i < model.CompletedCount; i++)
                    { writer.Write(((BeginnerTutorialStep)i).ToString()); writer.Write(model.CompletionCauseKeys[i]); }
                }
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(data.ToArray());
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte b in hash) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }

        public static string Serialize(BeginnerTutorialProgressModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("BeginnerTutorial"); writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("enabled", model.Enabled ? "true" : "false"); writer.WriteAttributeString("digest", StateDigest(model));
                for (int i = 0; i < model.CompletedCount; i++)
                {
                    writer.WriteStartElement("Completion"); writer.WriteAttributeString("step", ((BeginnerTutorialStep)i).ToString());
                    writer.WriteAttributeString("causeKey", model.CompletionCauseKeys[i]); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public static BeginnerTutorialProgressModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 65536) throw new ArgumentException("Tutorial XML is too large.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes)
                if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Unexpected document node.");
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "BeginnerTutorial" || root.NamespaceURI.Length != 0) throw new FormatException("Unexpected root.");
            RequireAttributes(root, new string[] { "version", "enabled", "digest" });
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string enabled = root.GetAttribute("enabled");
            if (enabled != "true" && enabled != "false") throw new FormatException("Invalid enabled flag.");
            string digest = root.GetAttribute("digest");
            if (digest.Length != 64) throw new FormatException("Invalid digest.");
            foreach (char c in digest) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) throw new FormatException("Invalid digest.");
            BeginnerTutorialProgressModel model = new BeginnerTutorialProgressModel();
            if (enabled == "false") model.Dismiss();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Completion" || element.NamespaceURI.Length != 0 || element.HasChildNodes) throw new FormatException("Unexpected completion content.");
                RequireAttributes(element, new string[] { "step", "causeKey" });
                if (model.CompletedCount >= 7 || element.GetAttribute("step") != ((BeginnerTutorialStep)model.CompletedCount).ToString()) throw new FormatException("Invalid step order.");
                model.CompleteStep((BeginnerTutorialStep)model.CompletedCount, element.GetAttribute("causeKey"));
            }
            if (!String.Equals(digest, StateDigest(model), StringComparison.Ordinal)) throw new FormatException("State digest mismatch.");
            return model;
        }

        private static void RequireAttributes(XmlElement element, string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
            foreach (XmlAttribute attribute in element.Attributes) if (attribute.NamespaceURI.Length != 0) throw new FormatException("Namespaced attributes are not allowed.");
        }
    }
}
