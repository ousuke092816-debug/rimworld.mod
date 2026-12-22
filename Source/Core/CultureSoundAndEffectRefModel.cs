using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // References are proposals for integration, not loaded game definitions. Verify
    // against the actual loaded DefDatabase before using them in a running game.
    public sealed class CultureSoundAndEffectRef
    {
        public string Key { get; private set; }
        public string SoundDefName { get; private set; }
        public string FleckDefName { get; private set; }
        public string RequiredDlc { get; private set; }
        internal CultureSoundAndEffectRef(string key, string sound, string fleck, string dlc)
        { Key = key; SoundDefName = sound; FleckDefName = fleck; RequiredDlc = dlc; }
    }

    public static class CultureSoundAndEffectRegistry
    {
        private static readonly ReadOnlyCollection<CultureSoundAndEffectRef> entries = Create();
        public static ReadOnlyCollection<CultureSoundAndEffectRef> Entries { get { return entries; } }

        private static void Add(List<CultureSoundAndEffectRef> list, string prefix, string names, string sound, string fleck, string dlc)
        {
            foreach (string name in names.Split(' ')) list.Add(new CultureSoundAndEffectRef(prefix + name, sound, fleck, dlc));
        }
        private static ReadOnlyCollection<CultureSoundAndEffectRef> Create()
        {
            List<CultureSoundAndEffectRef> list = new List<CultureSoundAndEffectRef>();
            Add(list, "INH_Arch_", "StarmoundSteleWall StarmoundArchive StarmoundRepairBench StarmoundAnchorLamp IrontreeGreenhouse IrontreeFence IrontreeBed IrontreeVat ForgeFurnace ForgeShieldWall ForgeAnvil ForgeGenerator WhitecrownWatchtower WhitecrownTable WhitecrownRack WhitecrownFloor TideringPurifier TideringSeawall TideringBasin TideringRack SkymarkTower SkymarkSignal SkymarkFrame SkymarkBench", "Building_Complete", "DustPuff", "");
            Add(list, "INH_Wep_", "StarmoundHammer ForgeMaul", "MeleeHit_Metal_Blunt", "DustPuff", "");
            Add(list, "INH_Wep_", "IrontreeSpear WhitecrownSpear TideringHarpoon SkymarkSword", "MeleeHit_Metal_Sharp", "DustPuff", "");
            Add(list, "INH_Wep_", "IrontreeBlowgun WhitecrownBow", "Bow_Recurve", "AirPuff", "");
            Add(list, "INH_Wep_", "StarmoundEchoGun ForgeShotgun TideringWaterJet", "Shot_Shotgun", "Smoke", "");
            Add(list, "INH_Wep_", "SkymarkRifle", "Shot_SniperRifle", "Smoke", "");
            Add(list, "INH_App_", "StarmoundArmor StarmoundMantle IrontreeCoat IrontreeHood ForgeArmor ForgeMask WhitecrownCoat WhitecrownHelm TideringCoat TideringBoots SkymarkCoat SkymarkGoggles", "Building_Complete", "DustPuff", "");
            Add(list, "INH_Good_", "StarmoundTablet StarmoundSalt IrontreeSap IrontreeFungus ForgeIron ForgeCeramic WhitecrownTextile WhitecrownMeat TideringSalt TideringMembrane SkymarkLens SkymarkFrameGood", "Building_Complete", "DustPuff", "");
            Add(list, "INH_Ritual_", "Starmound Irontree Forge Whitecrown Tidering Skymark", "RitualConclusion_Positive", "AirPuff", "Ludeon.RimWorld.Ideology");
            Add(list, "INH_Event_", "SwarmOmen", "Explosion_Smoke", "Smoke", "");
            Add(list, "INH_Event_", "SwarmRaidPressure", "Explosion_Bomb", "ExplosionFlash", "");
            list.Sort(delegate(CultureSoundAndEffectRef a, CultureSoundAndEffectRef b) { return StringComparer.Ordinal.Compare(a.Key, b.Key); });
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (CultureSoundAndEffectRef entry in list) if (!keys.Add(entry.Key)) throw new InvalidOperationException("Duplicate registry key.");
            if (list.Count != 68) throw new InvalidOperationException("Invalid registry size.");
            return list.AsReadOnly();
        }

        public static CultureSoundAndEffectRef Find(string key)
        {
            if (key == null) throw new ArgumentNullException("key");
            foreach (CultureSoundAndEffectRef entry in entries) if (String.Equals(entry.Key, key, StringComparison.Ordinal)) return entry;
            return null;
        }

        // Reject omissions, additions and duplicates, including a duplicated known key.
        public static bool HasExactItemCoverage(IEnumerable<string> itemDefNames)
        {
            if (itemDefNames == null) throw new ArgumentNullException("itemDefNames");
            HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (CultureSoundAndEffectRef entry in entries)
                if (entry.Key.StartsWith("INH_Arch_", StringComparison.Ordinal) || entry.Key.StartsWith("INH_Wep_", StringComparison.Ordinal) || entry.Key.StartsWith("INH_App_", StringComparison.Ordinal) || entry.Key.StartsWith("INH_Good_", StringComparison.Ordinal)) expected.Add(entry.Key);
            HashSet<string> actual = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in itemDefNames) if (name == null || !actual.Add(name)) return false;
            return expected.Count == 60 && actual.SetEquals(expected);
        }

        // The caller supplies names from the appropriate loaded Def type; do not
        // treat a SoundDef with the same name as a FleckDef or vice versa.
        public static ReadOnlyCollection<string> FindMissingReferences(IEnumerable<string> soundDefs, IEnumerable<string> fleckDefs)
        {
            if (soundDefs == null) throw new ArgumentNullException("soundDefs");
            if (fleckDefs == null) throw new ArgumentNullException("fleckDefs");
            HashSet<string> sounds = new HashSet<string>(soundDefs, StringComparer.Ordinal);
            HashSet<string> flecks = new HashSet<string>(fleckDefs, StringComparer.Ordinal);
            SortedSet<string> missing = new SortedSet<string>(StringComparer.Ordinal);
            foreach (CultureSoundAndEffectRef entry in entries)
            {
                if (!sounds.Contains(entry.SoundDefName)) missing.Add("SoundDef:" + entry.SoundDefName);
                if (!flecks.Contains(entry.FleckDefName)) missing.Add("FleckDef:" + entry.FleckDefName);
            }
            return new List<string>(missing).AsReadOnly();
        }
    }

    // This codec describes the registry itself; it does not emit RimWorld Def XML.
    // A digest detects corruption but is not a signature or proof of provenance.
    public static class CultureSoundAndEffectRefXmlCodec
    {
        private sealed class Utf8Writer : StringWriter
        { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }
        private static string Body()
        {
            using (Utf8Writer text = new Utf8Writer())
            {
                using (XmlWriter writer = XmlWriter.Create(text, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }))
                {
                    writer.WriteStartElement("Entries");
                    foreach (CultureSoundAndEffectRef entry in CultureSoundAndEffectRegistry.Entries)
                    {
                        writer.WriteStartElement("Entry");
                        writer.WriteAttributeString("key", entry.Key); writer.WriteAttributeString("sound", entry.SoundDefName);
                        writer.WriteAttributeString("fleck", entry.FleckDefName); writer.WriteAttributeString("dlc", entry.RequiredDlc);
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                return text.ToString();
            }
        }
        public static string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Body()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Write()
        { return "<CultureSoundAndEffectRegistry version=\"1\" sha256=\"" + Digest() + "\">" + Body() + "</CultureSoundAndEffectRegistry>"; }
        public static ReadOnlyCollection<CultureSoundAndEffectRef> Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 65536) throw new XmlException("Registry document too large.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 65536 };
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) while (reader.Read()) { }
            if (!String.Equals(xml, Write(), StringComparison.Ordinal)) throw new XmlException("Noncanonical or invalid registry document.");
            return CultureSoundAndEffectRegistry.Entries;
        }
    }
}
