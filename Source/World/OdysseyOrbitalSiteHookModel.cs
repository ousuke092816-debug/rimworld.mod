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
    public sealed class OrbitalRelaySite
    {
        public string CultureKey { get; private set; }
        public string JapaneseCulture { get; private set; }
        public string DefName { get; private set; }
        public bool IsOrbital { get; private set; }
        public int FuelCost { get; private set; }
        public int VacuumHazard { get; private set; }
        public int BlueprintBonusPercent { get; private set; }
        public int LensBonusPercent { get; private set; }
        public int CeramicBonusPercent { get; private set; }

        internal OrbitalRelaySite(string key, string japanese, bool orbital, int fuel, int hazard, int blueprint, int lens, int ceramic)
        {
            CultureKey = key; JapaneseCulture = japanese; IsOrbital = orbital;
            DefName = "INH_" + (orbital ? "OrbitalRelay_" : "SurfaceRelay_") + key;
            FuelCost = orbital ? fuel : 0; VacuumHazard = orbital ? hazard : 0;
            BlueprintBonusPercent = blueprint; LensBonusPercent = lens; CeramicBonusPercent = ceramic;
        }
    }

    public sealed class OrbitalInterceptionResult
    {
        public bool EventAvailable { get; private set; }
        public bool Intercepted { get; private set; }
        public int ThresholdPercent { get; private set; }
        public string EventKind { get { return EventAvailable ? "ReductionSwarmOrbitalInterception" : null; } }
        public string JapaneseLabel { get { return EventAvailable ? "還元群軌道迎撃" : null; } }
        internal OrbitalInterceptionResult(bool available, bool intercepted, int threshold)
        { EventAvailable = available; Intercepted = intercepted; ThresholdPercent = threshold; }
    }

    public sealed class OdysseyOrbitalSiteHookModel
    {
        public const string OdysseyPackageId = "Ludeon.RimWorld.Odyssey";
        internal static readonly string[] Keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly int[] Fuel = { 120, 150, 180, 135, 160, 110 };
        private static readonly int[] Hazard = { 2, 3, 4, 2, 3, 1 };
        private static readonly int[,] Bonus = { { 20, 10, 10 }, { 10, 10, 20 }, { 10, 10, 25 }, { 15, 20, 10 }, { 10, 15, 20 }, { 15, 25, 10 } };
        private readonly int[] attempts = new int[6];
        private readonly int[] interceptions = new int[6];
        public bool HasOdyssey { get; private set; }
        public OdysseyOrbitalSiteHookModel(bool hasOdyssey) { HasOdyssey = hasOdyssey; }

        internal static int Index(string key)
        {
            for (int i = 0; i < Keys.Length; i++) if (String.Equals(Keys[i], key, StringComparison.Ordinal)) return i;
            throw new ArgumentException("Unknown culture key.", "key");
        }
        private OrbitalRelaySite Site(int i)
        { return new OrbitalRelaySite(Keys[i], Japanese[i], HasOdyssey, Fuel[i], Hazard[i], Bonus[i, 0], Bonus[i, 1], Bonus[i, 2]); }
        public OrbitalRelaySite GetSite(string key) { return Site(Index(key)); }
        public ReadOnlyCollection<OrbitalRelaySite> Sites
        {
            get { List<OrbitalRelaySite> sites = new List<OrbitalRelaySite>(); for (int i = 0; i < Keys.Length; i++) sites.Add(Site(i)); return sites.AsReadOnly(); }
        }
        public int Attempts(string key) { return attempts[Index(key)]; }
        public int Interceptions(string key) { return interceptions[Index(key)]; }

        // Caller supplies a uniformly distributed roll in [0,99]. No RNG or game event is invoked here.
        public OrbitalInterceptionResult RollInterception(string key, int roll)
        {
            int i = Index(key);
            if (roll < 0 || roll > 99) throw new ArgumentOutOfRangeException("roll");
            if (!HasOdyssey) return new OrbitalInterceptionResult(false, false, 0);
            if (attempts[i] == Int32.MaxValue) throw new InvalidOperationException("Interception counter is full.");
            int threshold = Hazard[i] * 10; bool hit = roll < threshold;
            attempts[i]++; if (hit) interceptions[i]++;
            return new OrbitalInterceptionResult(true, hit, threshold);
        }
        internal void Restore(int i, int a, int hits)
        {
            if (a < 0 || hits < 0 || hits > a) throw new FormatException("Invalid interception counters.");
            attempts[i] = a; interceptions[i] = hits;
        }

        // Templates use vanilla classes. Hosting gameplay requires a separate adapter.
        // Surface defs are always emitted, so fallback identifiers resolve without Odyssey.
        public static string ExportWorldObjectDefsXml()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("Defs");
                for (int mode = 0; mode < 2; mode++)
                {
                    OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(mode == 1);
                    foreach (OrbitalRelaySite site in model.Sites)
                    {
                        w.WriteStartElement("WorldObjectDef"); w.WriteAttributeString("ParentName", site.IsOrbital ? "SpaceBase" : "StaticWorldObjectBase");
                        if (site.IsOrbital) w.WriteAttributeString("MayRequire", OdysseyPackageId);
                        w.WriteElementString("defName", site.DefName);
                        w.WriteElementString("label", site.CultureKey + (site.IsOrbital ? " orbital relay" : " high-altitude relay"));
                        w.WriteElementString("description", "A relay associated with the Inheritance Sphere.");
                        if (site.IsOrbital) w.WriteElementString("expandingIconTexture", "World/WorldObjects/Expanding/SettlementPlatform");
                        else
                        {
                            w.WriteElementString("worldObjectClass", "AbandonedSettlement");
                            w.WriteElementString("texture", "World/WorldObjects/TribalSettlement");
                            w.WriteElementString("canHaveMap", "false");
                        }
                        w.WriteEndElement();
                    }
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
    }

    public static class OdysseyOrbitalSiteHookXmlCodec
    {
        private static string Payload(OdysseyOrbitalSiteHookModel model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("OrbitalState"); w.WriteAttributeString("version", "1");
                foreach (string key in OdysseyOrbitalSiteHookModel.Keys)
                {
                    w.WriteStartElement("Site"); w.WriteAttributeString("culture", key);
                    w.WriteAttributeString("attempts", model.Attempts(key).ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("interceptions", model.Interceptions(key).ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Digest(string payload)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public static string Write(OdysseyOrbitalSiteHookModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            string payload = Payload(model); return "<OrbitalSave digest=\"" + Digest(payload) + "\">" + payload + "</OrbitalSave>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        public static OdysseyOrbitalSiteHookModel Read(string xml, bool hasOdyssey)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 16384;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "OrbitalSave") throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid payload.");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "OrbitalState") throw new FormatException("Invalid state.");
            Attributes(payload, "version"); if (payload.GetAttribute("version") != "1" || payload.ChildNodes.Count != 6) throw new FormatException("Unsupported state.");
            OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(hasOdyssey);
            for (int i = 0; i < 6; i++)
            {
                XmlElement site = payload.ChildNodes[i] as XmlElement;
                if (site == null || site.Name != "Site" || site.HasChildNodes) throw new FormatException("Invalid site.");
                Attributes(site, "culture", "attempts", "interceptions");
                if (site.GetAttribute("culture") != OdysseyOrbitalSiteHookModel.Keys[i]) throw new FormatException("Invalid culture order.");
                int a, hits;
                if (!Int32.TryParse(site.GetAttribute("attempts"), NumberStyles.None, CultureInfo.InvariantCulture, out a) ||
                    !Int32.TryParse(site.GetAttribute("interceptions"), NumberStyles.None, CultureInfo.InvariantCulture, out hits)) throw new FormatException("Invalid counter.");
                model.Restore(i, a, hits);
            }
            // Canonical representation rejects all unknown nodes, alternate spellings and digest mismatch.
            if (!String.Equals(xml, Write(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical state or digest mismatch.");
            return model;
        }
    }
}
