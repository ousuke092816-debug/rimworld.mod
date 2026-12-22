using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum EducationAgeStage { Baby, Child, Teen, Adult }

    public sealed class EducationTutor
    {
        public string Id { get; private set; }
        public int Age { get; private set; }
        public EducationTutor(string id, int age)
        {
            DelegatedEducationAndChildcareModel.CheckId(id);
            if (age < 18 || age > 200) throw new ArgumentOutOfRangeException("age");
            Id = id; Age = age;
        }
    }

    public sealed class EducationLearner
    {
        public string Id { get; private set; }
        public int Age { get; private set; }
        public bool FoodSecure { get; private set; }
        public bool Safe { get; private set; }
        public int Learning { get; private set; }
        public int GrowthTier { get; private set; }
        public string TutorId { get; private set; }
        public EducationAgeStage Stage { get { return Age < 3 ? EducationAgeStage.Baby : Age < 13 ? EducationAgeStage.Child : Age < 18 ? EducationAgeStage.Teen : EducationAgeStage.Adult; } }
        // Cumulative entitlements, not individual game traits or skill passions.
        public int TraitMilestones { get { return (GrowthTier >= 3 ? 1 : 0) + (GrowthTier >= 5 ? 1 : 0) + (GrowthTier >= 7 ? 1 : 0); } }
        public int PassionMilestones { get { return GrowthTier / 2; } }

        public EducationLearner(string id, int age, bool foodSecure, bool safe, int learning, int growthTier, string tutorId)
        {
            DelegatedEducationAndChildcareModel.CheckId(id);
            if (age < 0 || age > 200) throw new ArgumentOutOfRangeException("age");
            if (learning < 0 || learning > 100) throw new ArgumentOutOfRangeException("learning");
            if (growthTier < 0 || growthTier > 8) throw new ArgumentOutOfRangeException("growthTier");
            if (age < 3 && growthTier != 0) throw new ArgumentException("Babies cannot have growth tiers.");
            if (tutorId != null) DelegatedEducationAndChildcareModel.CheckId(tutorId);
            if (age < 3 && tutorId != null) throw new ArgumentException("Babies cannot attend lessons.");
            Id = id; Age = age; FoodSecure = foodSecure; Safe = safe; Learning = learning; GrowthTier = growthTier; TutorId = tutorId;
        }
    }

    // A detached, immutable colony snapshot. Care observations and actual resources are supplied by the host.
    public sealed class DelegatedEducationAndChildcareModel
    {
        public const int MaximumPupilsPerTutor = 3;
        private readonly ReadOnlyCollection<EducationTutor> tutors;
        private readonly ReadOnlyCollection<EducationLearner> learners;
        public bool BiotechActive { get; private set; }
        public ReadOnlyCollection<EducationTutor> Tutors { get { return tutors; } }
        public ReadOnlyCollection<EducationLearner> Learners { get { return learners; } }
        public bool YouthCareSecure
        {
            get { foreach (EducationLearner p in learners) if (p.Age < 18 && (!p.FoodSecure || !p.Safe)) return false; return true; }
        }

        internal static void CheckId(string id)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 128) throw new ArgumentException("Invalid identifier.");
            for (int i = 0; i < id.Length; i++)
                if (!((id[i] >= 'a' && id[i] <= 'z') || (id[i] >= 'A' && id[i] <= 'Z') || (id[i] >= '0' && id[i] <= '9') || id[i] == '_')) throw new ArgumentException("Invalid identifier.");
        }

        public DelegatedEducationAndChildcareModel(bool biotechActive, IEnumerable<EducationTutor> tutorItems, IEnumerable<EducationLearner> learnerItems)
        {
            if (tutorItems == null || learnerItems == null) throw new ArgumentNullException("tutorItems or learnerItems");
            SortedDictionary<string, EducationTutor> ts = new SortedDictionary<string, EducationTutor>(StringComparer.Ordinal);
            SortedDictionary<string, EducationLearner> ls = new SortedDictionary<string, EducationLearner>(StringComparer.Ordinal);
            foreach (EducationTutor t in tutorItems) { if (t == null || ts.Count >= 10000) throw new ArgumentException("Invalid tutor collection."); ts.Add(t.Id, t); }
            Dictionary<string, int> loads = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (EducationLearner p in learnerItems)
            {
                if (p == null || ls.Count >= 10000) throw new ArgumentException("Invalid learner collection.");
                if (!biotechActive && p.Age < 18) throw new ArgumentException("Youth require Biotech.");
                if (ts.ContainsKey(p.Id)) throw new ArgumentException("A tutor cannot also be a learner.");
                if (p.TutorId != null)
                {
                    if (!ts.ContainsKey(p.TutorId)) throw new ArgumentException("Unknown tutor.");
                    int load; loads.TryGetValue(p.TutorId, out load); load++;
                    if (load > MaximumPupilsPerTutor) throw new ArgumentException("Tutor workload exceeded.");
                    loads[p.TutorId] = load;
                }
                ls.Add(p.Id, p);
            }
            BiotechActive = biotechActive; tutors = new List<EducationTutor>(ts.Values).AsReadOnly(); learners = new List<EducationLearner>(ls.Values).AsReadOnly();
        }

        // Positive learning and growth require a tutor and care for every youth; loss can occur independently.
        public DelegatedEducationAndChildcareModel AdjustLearning(string learnerId, int delta)
        {
            if (delta < -100 || delta > 100) throw new ArgumentOutOfRangeException("delta");
            EducationLearner p = FindLearner(learnerId);
            if (delta > 0) RequireLesson(p);
            int value = Math.Max(0, Math.Min(100, p.Learning + delta));
            return Replace(new EducationLearner(p.Id, p.Age, p.FoodSecure, p.Safe, value, p.GrowthTier, p.TutorId));
        }

        public DelegatedEducationAndChildcareModel RecordGrowthMoment(string learnerId, int tier)
        {
            EducationLearner p = FindLearner(learnerId);
            if (!BiotechActive || p.Age < 3 || p.Age >= 18) throw new InvalidOperationException("Growth moments require a child or teen with Biotech active.");
            if (tier < 0 || tier > 8 || tier < p.GrowthTier) throw new ArgumentOutOfRangeException("tier");
            if (tier > p.GrowthTier) RequireLesson(p);
            return Replace(new EducationLearner(p.Id, p.Age, p.FoodSecure, p.Safe, p.Learning, tier, p.TutorId));
        }

        private EducationLearner FindLearner(string id)
        {
            CheckId(id); foreach (EducationLearner p in learners) if (p.Id == id) return p;
            throw new ArgumentException("Unknown learner.");
        }
        private void RequireLesson(EducationLearner p)
        {
            if (p.Age < 3 || p.TutorId == null || !p.FoodSecure || !p.Safe || !YouthCareSecure) throw new InvalidOperationException("Care and a tutor are required before learning.");
        }
        private DelegatedEducationAndChildcareModel Replace(EducationLearner replacement)
        {
            List<EducationLearner> copy = new List<EducationLearner>();
            foreach (EducationLearner p in learners) copy.Add(p.Id == replacement.Id ? replacement : p);
            return new DelegatedEducationAndChildcareModel(BiotechActive, tutors, copy);
        }
    }

    // Strict canonical XML and corruption detection; the digest is not an authenticity signature.
    public static class DelegatedEducationAndChildcareXmlCodec
    {
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Bool(bool b) { return b ? "true" : "false"; }
        private static string Payload(DelegatedEducationAndChildcareModel model)
        {
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(sb, settings))
            {
                w.WriteStartElement("education"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("biotech", Bool(model.BiotechActive));
                foreach (EducationTutor t in model.Tutors)
                { w.WriteStartElement("tutor"); w.WriteAttributeString("id", t.Id); w.WriteAttributeString("age", Number(t.Age)); w.WriteEndElement(); }
                foreach (EducationLearner p in model.Learners)
                {
                    w.WriteStartElement("learner"); w.WriteAttributeString("id", p.Id); w.WriteAttributeString("age", Number(p.Age));
                    w.WriteAttributeString("food", Bool(p.FoodSecure)); w.WriteAttributeString("safe", Bool(p.Safe));
                    w.WriteAttributeString("learning", Number(p.Learning)); w.WriteAttributeString("tier", Number(p.GrowthTier));
                    if (p.TutorId != null) w.WriteAttributeString("tutor", p.TutorId);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return sb.ToString();
        }
        private static string Digest(string payload)
        {
            byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder sb = new StringBuilder(); foreach (byte b in hash) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return sb.ToString();
        }
        public static string Encode(DelegatedEducationAndChildcareModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            string payload = Payload(model);
            return "<snapshot sha256=\"" + Digest(payload) + "\">" + payload + "</snapshot>";
        }
        private static int IntAttribute(XmlElement e, string name)
        {
            int value; if (!Int32.TryParse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid " + name); return value;
        }
        private static bool BoolAttribute(XmlElement e, string name)
        {
            string value = e.GetAttribute(name); if (value == "true") return true; if (value == "false") return false; throw new FormatException("Invalid " + name);
        }
        public static DelegatedEducationAndChildcareModel Decode(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement body = root.FirstChild as XmlElement;
            if (body == null || body.Name != "education" || body.GetAttribute("version") != "1") throw new FormatException("Invalid education data.");
            bool biotech = BoolAttribute(body, "biotech");
            List<EducationTutor> tutors = new List<EducationTutor>(); List<EducationLearner> learners = new List<EducationLearner>();
            foreach (XmlNode node in body.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid item.");
                if (e.Name == "tutor") tutors.Add(new EducationTutor(e.GetAttribute("id"), IntAttribute(e, "age")));
                else if (e.Name == "learner") learners.Add(new EducationLearner(e.GetAttribute("id"), IntAttribute(e, "age"), BoolAttribute(e, "food"), BoolAttribute(e, "safe"), IntAttribute(e, "learning"), IntAttribute(e, "tier"), e.HasAttribute("tutor") ? e.GetAttribute("tutor") : null));
                else throw new FormatException("Unknown item.");
            }
            DelegatedEducationAndChildcareModel result = new DelegatedEducationAndChildcareModel(biotech, tutors, learners);
            if (!String.Equals(xml, Encode(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
