using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Standalone policy: completion awards the caller-specified nonnegative XP once.
    public sealed class MasterApprenticePair
    {
        public string MasterId { get; private set; }
        public string ApprenticeId { get; private set; }
        public string SkillId { get; private set; }
        public int Progress { get; private set; }
        public int AwardExperience { get; private set; }
        public bool Awarded { get; private set; }

        public MasterApprenticePair(string masterId, string apprenticeId, string skillId, int progress, int awardExperience, bool awarded)
        {
            MasterApprenticeSkillTransferModel.ValidateText(masterId, "masterId");
            MasterApprenticeSkillTransferModel.ValidateText(apprenticeId, "apprenticeId");
            MasterApprenticeSkillTransferModel.ValidateText(skillId, "skillId");
            if (String.Equals(masterId, apprenticeId, StringComparison.Ordinal)) throw new ArgumentException("Master and apprentice must differ.");
            if (progress < 0 || progress > 100) throw new ArgumentOutOfRangeException("progress");
            if (awardExperience < 0) throw new ArgumentOutOfRangeException("awardExperience");
            if (awarded && progress != 100) throw new ArgumentException("An award requires completed training.");
            MasterId = masterId; ApprenticeId = apprenticeId; SkillId = skillId;
            Progress = progress; AwardExperience = awardExperience; Awarded = awarded;
        }
    }

    public sealed class MasterApprenticeSkillTransferModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<MasterApprenticePair> pairs;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<MasterApprenticePair> Pairs { get { return pairs; } }

        internal static void ValidateText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Value must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        public MasterApprenticeSkillTransferModel(IEnumerable<string> enabledDlcs, IEnumerable<MasterApprenticePair> registrations)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (registrations == null) throw new ArgumentNullException("registrations");
            List<string> d = new List<string>();
            foreach (string item in enabledDlcs)
            {
                ValidateText(item, "enabledDlcs");
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (d.Contains(item)) throw new ArgumentException("Duplicate DLC.");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            List<MasterApprenticePair> p = new List<MasterApprenticePair>();
            foreach (MasterApprenticePair item in registrations)
            {
                if (item == null) throw new ArgumentException("Null registration.");
                foreach (MasterApprenticePair existing in p)
                    if (existing.MasterId == item.MasterId && existing.ApprenticeId == item.ApprenticeId) throw new ArgumentException("Duplicate master-apprentice pair.");
                p.Add(item);
            }
            p.Sort(delegate(MasterApprenticePair a, MasterApprenticePair b) {
                int c = StringComparer.Ordinal.Compare(a.MasterId, b.MasterId);
                return c != 0 ? c : StringComparer.Ordinal.Compare(a.ApprenticeId, b.ApprenticeId);
            });
            dlcs = d.AsReadOnly(); pairs = p.AsReadOnly();
        }

        public MasterApprenticeSkillTransferModel Register(string masterId, string apprenticeId, string skillId, int awardExperience)
        {
            List<MasterApprenticePair> next = new List<MasterApprenticePair>(pairs);
            next.Add(new MasterApprenticePair(masterId, apprenticeId, skillId, 0, awardExperience, false));
            return new MasterApprenticeSkillTransferModel(dlcs, next);
        }

        // Returns a new snapshot; experience is emitted once when completion is claimed.
        public MasterApprenticeSkillTransferModel Train(string masterId, string apprenticeId, int progressIncrease, out int experienceGranted)
        {
            ValidateText(masterId, "masterId"); ValidateText(apprenticeId, "apprenticeId");
            if (progressIncrease < 0 || progressIncrease > 100) throw new ArgumentOutOfRangeException("progressIncrease");
            List<MasterApprenticePair> next = new List<MasterApprenticePair>(pairs);
            for (int i = 0; i < next.Count; i++)
            {
                MasterApprenticePair p = next[i];
                if (p.MasterId != masterId || p.ApprenticeId != apprenticeId) continue;
                int progress = Math.Min(100, p.Progress + progressIncrease);
                int award = progress == 100 && !p.Awarded ? p.AwardExperience : 0;
                next[i] = new MasterApprenticePair(p.MasterId, p.ApprenticeId, p.SkillId, progress, p.AwardExperience, p.Awarded || progress == 100);
                MasterApprenticeSkillTransferModel result = new MasterApprenticeSkillTransferModel(dlcs, next);
                experienceGranted = award;
                return result;
            }
            throw new ArgumentException("Pair not found.");
        }

        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(buffer, settings))
            {
                w.WriteStartElement("SkillTransfer"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("Dlcs");
                foreach (string d in dlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("Pairs");
                foreach (MasterApprenticePair p in pairs)
                {
                    w.WriteStartElement("Pair"); w.WriteAttributeString("master", p.MasterId); w.WriteAttributeString("apprentice", p.ApprenticeId);
                    w.WriteAttributeString("skill", p.SkillId); w.WriteAttributeString("progress", XmlConvert.ToString(p.Progress));
                    w.WriteAttributeString("experience", XmlConvert.ToString(p.AwardExperience)); w.WriteAttributeString("awarded", XmlConvert.ToString(p.Awarded)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return buffer.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder();
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string Serialize()
        {
            return "<Envelope digest=\"" + Digest() + "\">" + Payload() + "</Envelope>";
        }
        public static MasterApprenticeSkillTransferModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Envelope" || root.ChildNodes.Count != 1) throw new FormatException("Invalid envelope.");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "SkillTransfer" || payload.GetAttribute("version") != "1" || payload.ChildNodes.Count != 2) throw new FormatException("Invalid payload.");
            XmlElement ds = payload.ChildNodes[0] as XmlElement; XmlElement ps = payload.ChildNodes[1] as XmlElement;
            if (ds == null || ps == null || ds.Name != "Dlcs" || ps.Name != "Pairs") throw new FormatException("Invalid collections.");
            List<string> d = new List<string>(); List<MasterApprenticePair> p = new List<MasterApprenticePair>();
            foreach (XmlNode node in ds.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "Dlc") throw new FormatException("Invalid DLC.");
                d.Add(e.GetAttribute("name"));
            }
            foreach (XmlNode node in ps.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "Pair") throw new FormatException("Invalid pair.");
                p.Add(new MasterApprenticePair(e.GetAttribute("master"), e.GetAttribute("apprentice"), e.GetAttribute("skill"), XmlConvert.ToInt32(e.GetAttribute("progress")), XmlConvert.ToInt32(e.GetAttribute("experience")), XmlConvert.ToBoolean(e.GetAttribute("awarded"))));
            }
            MasterApprenticeSkillTransferModel model = new MasterApprenticeSkillTransferModel(d, p);
            // Exact canonical representation rejects extra attributes, nodes, aliases, and digest changes.
            if (!String.Equals(xml, model.Serialize(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
