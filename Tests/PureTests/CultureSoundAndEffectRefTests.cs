using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureSoundAndEffectRefTests
    {
        private static readonly string[] Sounds = { "Building_Complete", "MeleeHit_Metal_Blunt", "MeleeHit_Metal_Sharp", "Bow_Recurve", "Shot_Shotgun", "Shot_SniperRifle", "RitualConclusion_Positive", "Explosion_Smoke", "Explosion_Bomb" };
        private static readonly string[] Flecks = { "DustPuff", "AirPuff", "Smoke", "ExplosionFlash" };
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private static List<string> ItemNames()
        {
            List<string> result = new List<string>();
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60()) result.Add(item.DefName);
            return result;
        }

        private static string ExpectedItemSound(string id)
        {
            if (!id.StartsWith("INH_Wep_", StringComparison.Ordinal)) return "Building_Complete";
            switch (id)
            {
                case "INH_Wep_StarmoundHammer": case "INH_Wep_ForgeMaul": return "MeleeHit_Metal_Blunt";
                case "INH_Wep_IrontreeSpear": case "INH_Wep_WhitecrownSpear":
                case "INH_Wep_TideringHarpoon": case "INH_Wep_SkymarkSword": return "MeleeHit_Metal_Sharp";
                case "INH_Wep_IrontreeBlowgun": case "INH_Wep_WhitecrownBow": return "Bow_Recurve";
                case "INH_Wep_StarmoundEchoGun": case "INH_Wep_ForgeShotgun":
                case "INH_Wep_TideringWaterJet": return "Shot_Shotgun";
                case "INH_Wep_SkymarkRifle": return "Shot_SniperRifle";
                default: throw new Exception("Unexpected weapon: " + id);
            }
        }

        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }

        private static void RejectXml(string xml)
        {
            PureAssert.Throws<XmlException>(delegate { CultureSoundAndEffectRefXmlCodec.Read(xml); });
        }

        public static void Register(TestSuiteRunner runner)
        {
            List<string> items = ItemNames();
            string xml = CultureSoundAndEffectRefXmlCodec.Write();
            runner.Add("Sound registry exact catalogue coverage", delegate {
                PureAssert.AreEqual(60, items.Count);
                PureAssert.AreEqual(60, new HashSet<string>(items, StringComparer.Ordinal).Count);
                PureAssert.IsTrue(CultureSoundAndEffectRegistry.HasExactItemCoverage(items));
                List<string> reversed = new List<string>(items); reversed.Reverse();
                PureAssert.IsTrue(CultureSoundAndEffectRegistry.HasExactItemCoverage(reversed));
            });
            foreach (string itemName in items)
            {
                string id = itemName;
                runner.Add("Sound item lookup " + id, delegate {
                    CultureSoundAndEffectRef entry = CultureSoundAndEffectRegistry.Find(id);
                    PureAssert.IsNotNull(entry);
                    PureAssert.AreEqual(id, entry.Key);
                    PureAssert.AreEqual("", entry.RequiredDlc);
                    PureAssert.IsTrue(Array.IndexOf(Sounds, entry.SoundDefName) >= 0);
                    PureAssert.IsTrue(Array.IndexOf(Flecks, entry.FleckDefName) >= 0);
                    string expectedSound = ExpectedItemSound(id);
                    PureAssert.AreEqual(expectedSound, entry.SoundDefName);
                    PureAssert.AreEqual(expectedSound == "Bow_Recurve" ? "AirPuff" :
                        expectedSound.StartsWith("Shot_", StringComparison.Ordinal) ? "Smoke" : "DustPuff", entry.FleckDefName);
                    PureAssert.IsTrue(Object.ReferenceEquals(entry, CultureSoundAndEffectRegistry.Find(id)));
                });
                runner.Add("Sound item omission and typo " + id, delegate {
                    List<string> changed = new List<string>(items);
                    PureAssert.IsTrue(changed.Remove(id));
                    PureAssert.IsFalse(CultureSoundAndEffectRegistry.HasExactItemCoverage(changed));
                    changed.Add(id + "_typo");
                    PureAssert.IsFalse(CultureSoundAndEffectRegistry.HasExactItemCoverage(changed));
                });
            }
            foreach (string cultureName in Cultures)
            {
                string id = "INH_Ritual_" + cultureName;
                runner.Add("Sound ritual coverage " + id, delegate {
                    CultureSoundAndEffectRef entry = CultureSoundAndEffectRegistry.Find(id);
                    PureAssert.IsNotNull(entry);
                    PureAssert.AreEqual("RitualConclusion_Positive", entry.SoundDefName);
                    PureAssert.AreEqual("AirPuff", entry.FleckDefName);
                    PureAssert.AreEqual("Ludeon.RimWorld.Ideology", entry.RequiredDlc);
                });
            }
            runner.Add("Sound registry identity order and allowlists", delegate {
                ReadOnlyCollection<CultureSoundAndEffectRef> entries = CultureSoundAndEffectRegistry.Entries;
                PureAssert.AreEqual(68, entries.Count);
                HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
                HashSet<string> sounds = new HashSet<string>(StringComparer.Ordinal);
                HashSet<string> flecks = new HashSet<string>(StringComparer.Ordinal);
                int rituals = 0, events = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    CultureSoundAndEffectRef entry = entries[i];
                    PureAssert.IsTrue(keys.Add(entry.Key));
                    PureAssert.IsTrue(Regex.IsMatch(entry.Key, @"\A[A-Za-z0-9_]+\z"));
                    if (i > 0) PureAssert.IsTrue(StringComparer.Ordinal.Compare(entries[i - 1].Key, entry.Key) < 0);
                    PureAssert.IsTrue(Object.ReferenceEquals(entry, CultureSoundAndEffectRegistry.Find(entry.Key)));
                    sounds.Add(entry.SoundDefName); flecks.Add(entry.FleckDefName);
                    if (entry.Key.StartsWith("INH_Ritual_", StringComparison.Ordinal)) rituals++;
                    else PureAssert.AreEqual("", entry.RequiredDlc);
                    if (entry.Key.StartsWith("INH_Event_", StringComparison.Ordinal)) events++;
                    PureAssert.AreEqual(-1, entry.SoundDefName.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
                }
                PureAssert.AreEqual(6, rituals); PureAssert.AreEqual(2, events);
                PureAssert.IsTrue(sounds.SetEquals(Sounds)); PureAssert.IsTrue(flecks.SetEquals(Flecks));
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<CultureSoundAndEffectRef>)entries).Clear(); });
            });
            runner.Add("Sound event mappings", delegate {
                PureAssert.AreEqual("Explosion_Smoke", CultureSoundAndEffectRegistry.Find("INH_Event_SwarmOmen").SoundDefName);
                PureAssert.AreEqual("Smoke", CultureSoundAndEffectRegistry.Find("INH_Event_SwarmOmen").FleckDefName);
                PureAssert.AreEqual("Explosion_Bomb", CultureSoundAndEffectRegistry.Find("INH_Event_SwarmRaidPressure").SoundDefName);
                PureAssert.AreEqual("ExplosionFlash", CultureSoundAndEffectRegistry.Find("INH_Event_SwarmRaidPressure").FleckDefName);
            });
            runner.Add("Sound lookup and coverage invalid inputs", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { CultureSoundAndEffectRegistry.Find(null); });
                PureAssert.IsNull(CultureSoundAndEffectRegistry.Find(""));
                PureAssert.IsNull(CultureSoundAndEffectRegistry.Find(items[0].ToLowerInvariant()));
                PureAssert.Throws<ArgumentNullException>(delegate { CultureSoundAndEffectRegistry.HasExactItemCoverage(null); });
                PureAssert.IsFalse(CultureSoundAndEffectRegistry.HasExactItemCoverage(new string[0]));
                List<string> changed = new List<string>(items); changed.Add(items[0]);
                PureAssert.IsFalse(CultureSoundAndEffectRegistry.HasExactItemCoverage(changed));
                changed = new List<string>(items); changed.Add(null);
                PureAssert.IsFalse(CultureSoundAndEffectRegistry.HasExactItemCoverage(changed));
                changed = new List<string>(items); changed.Add("INH_Event_SwarmOmen");
                PureAssert.IsFalse(CultureSoundAndEffectRegistry.HasExactItemCoverage(changed));
            });
            runner.Add("Sound typed references complete", delegate {
                PureAssert.AreEqual(0, CultureSoundAndEffectRegistry.FindMissingReferences(Sounds, Flecks).Count);
                PureAssert.Throws<ArgumentNullException>(delegate { CultureSoundAndEffectRegistry.FindMissingReferences(null, Flecks); });
                PureAssert.Throws<ArgumentNullException>(delegate { CultureSoundAndEffectRegistry.FindMissingReferences(Sounds, null); });
                PureAssert.AreEqual(Sounds.Length + Flecks.Length, CultureSoundAndEffectRegistry.FindMissingReferences(Flecks, Sounds).Count);
            });
            foreach (string nameValue in Sounds)
            {
                string name = nameValue;
                runner.Add("Sound whitelist detects typo and Anomaly replacement " + name, delegate {
                    List<string> supplied = new List<string>(Sounds); supplied.Remove(name); supplied.Add(name + "_typo");
                    ReadOnlyCollection<string> missing = CultureSoundAndEffectRegistry.FindMissingReferences(supplied, Flecks);
                    PureAssert.AreEqual(1, missing.Count); PureAssert.AreEqual("SoundDef:" + name, missing[0]);
                    supplied.Remove(name + "_typo"); supplied.Add("Anomaly_Entity_Sound");
                    missing = CultureSoundAndEffectRegistry.FindMissingReferences(supplied, Flecks);
                    PureAssert.AreEqual(1, missing.Count); PureAssert.AreEqual("SoundDef:" + name, missing[0]);
                });
            }
            foreach (string nameValue in Flecks)
            {
                string name = nameValue;
                runner.Add("Fleck whitelist detects typo " + name, delegate {
                    List<string> supplied = new List<string>(Flecks); supplied.Remove(name); supplied.Add(name + "_typo");
                    ReadOnlyCollection<string> missing = CultureSoundAndEffectRegistry.FindMissingReferences(Sounds, supplied);
                    PureAssert.AreEqual(1, missing.Count); PureAssert.AreEqual("FleckDef:" + name, missing[0]);
                });
            }
            runner.Add("Missing references sorted unique and immutable", delegate {
                ReadOnlyCollection<string> missing = CultureSoundAndEffectRegistry.FindMissingReferences(new string[0], new string[0]);
                PureAssert.AreEqual(Sounds.Length + Flecks.Length, missing.Count);
                for (int i = 1; i < missing.Count; i++) PureAssert.IsTrue(StringComparer.Ordinal.Compare(missing[i - 1], missing[i]) < 0);
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<string>)missing).Clear(); });
                PureAssert.AreEqual(0, CultureSoundAndEffectRegistry.FindMissingReferences(new List<string>(Sounds) { "Anomaly_Entity_Sound" }, Flecks).Count);
            });
            runner.Add("Sound XML round trip and independent digest", delegate {
                ReadOnlyCollection<CultureSoundAndEffectRef> decoded = CultureSoundAndEffectRefXmlCodec.Read(xml);
                PureAssert.AreEqual(68, decoded.Count);
                PureAssert.IsTrue(Object.ReferenceEquals(CultureSoundAndEffectRegistry.Entries, decoded));
                PureAssert.AreEqual(xml, CultureSoundAndEffectRefXmlCodec.Write());
                XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml);
                PureAssert.AreEqual("CultureSoundAndEffectRegistry", doc.DocumentElement.Name);
                PureAssert.AreEqual("1", doc.DocumentElement.GetAttribute("version"));
                PureAssert.AreEqual(68, doc.SelectNodes("/CultureSoundAndEffectRegistry/Entries/Entry").Count);
                string body = xml.Substring(xml.IndexOf("<Entries>", StringComparison.Ordinal));
                body = body.Substring(0, body.IndexOf("</Entries>", StringComparison.Ordinal) + "</Entries>".Length);
                PureAssert.AreEqual(Hash(body), doc.DocumentElement.GetAttribute("sha256"));
                PureAssert.AreEqual(Hash(body), CultureSoundAndEffectRefXmlCodec.Digest());
                PureAssert.IsTrue(Regex.IsMatch(Hash(body), @"\A[0-9a-f]{64}\z"));
            });
            string[] altered = {
                xml.Replace("version=\"1\"", "version=\"2\""),
                xml.Replace("sha256=\"", "sha256=\"0"),
                xml.Replace("Building_Complete", "Building_Complet"),
                xml.Replace("Building_Complete", "Anomaly_Entity_Sound"),
                xml.Replace("DustPuff", "DustPuf"),
                xml.Replace("Ludeon.RimWorld.Ideology", "Ludeon.RimWorld.Anomaly"),
                xml.Replace("INH_Ritual_Starmound", "INH_Ritual_Starmond"),
                xml.Replace("<Entries>", "<Entries extra=\"1\">"),
                xml.Replace("<Entries>", "<Entries><Entry key=\"extra\" />"),
                xml.Replace("<Entries>", "<Entries><!-- added -->"),
                " " + xml,
                xml + " ",
                xml.Replace("<Entries>", "<Entries>\n"),
                xml.Replace("<Entries>", "<entries>"),
                "<!DOCTYPE CultureSoundAndEffectRegistry [<!ENTITY x 'bad'>]>" + xml,
                new string('x', 65537),
                "<CultureSoundAndEffectRegistry>"
            };
            for (int i = 0; i < altered.Length; i++)
            {
                int index = i;
                runner.Add("Sound XML rejects tampering " + index, delegate {
                    PureAssert.AreNotEqual(xml, altered[index]); RejectXml(altered[index]);
                });
            }
            runner.Add("Sound XML rejects changed body even with recomputed digest", delegate {
                string changed = xml.Replace("Building_Complete", "Building_Complet");
                int start = changed.IndexOf("<Entries>", StringComparison.Ordinal);
                int end = changed.IndexOf("</Entries>", StringComparison.Ordinal) + "</Entries>".Length;
                changed = changed.Replace(CultureSoundAndEffectRefXmlCodec.Digest(), Hash(changed.Substring(start, end - start)));
                RejectXml(changed);
                PureAssert.Throws<ArgumentNullException>(delegate { CultureSoundAndEffectRefXmlCodec.Read(null); });
            });
        }
    }
}
