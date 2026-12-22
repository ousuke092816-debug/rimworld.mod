using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class RimWorld17QuestRewardInjectorTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly int[] Budgets = { 600, 1800, 5000, 12000 };
        private static readonly QuestRewardDlc[] Requirements = {
            QuestRewardDlc.None, QuestRewardDlc.Royalty, QuestRewardDlc.None, QuestRewardDlc.None,
            QuestRewardDlc.Biotech, QuestRewardDlc.Biotech, QuestRewardDlc.Odyssey, QuestRewardDlc.Ideology
        };

        private static QuestRewardOffer Generate(int mask, int tier, int seed)
        {
            return RimWorld17QuestRewardInjectorModel.Generate(Cultures[(mask + tier) % Cultures.Length],
                (QuestRewardTier)tier, (QuestRewardDlc)mask, seed);
        }

        private static string BundleKey(QuestRewardBundle bundle)
        {
            int a = (int)bundle.ItemAt(0).Kind;
            int b = (int)bundle.ItemAt(1).Kind;
            return Math.Min(a, b) + ":" + Math.Max(a, b);
        }

        private static void CheckOffer(int mask, int tier, int seed)
        {
            QuestRewardOffer offer = Generate(mask, tier, seed);
            PureAssert.AreEqual(Cultures[(mask + tier) % Cultures.Length], offer.Culture);
            PureAssert.AreEqual((QuestRewardTier)tier, offer.Tier);
            PureAssert.AreEqual((QuestRewardDlc)mask, offer.Dlc);
            PureAssert.AreEqual(seed, offer.Seed);
            PureAssert.AreEqual(Budgets[tier], offer.Budget);
            PureAssert.AreEqual(3, offer.Count);
            HashSet<string> choices = new HashSet<string>();
            for (int i = 0; i < offer.Count; i++)
            {
                QuestRewardBundle bundle = offer.BundleAt(i);
                PureAssert.AreEqual(2, bundle.Count);
                PureAssert.IsTrue(choices.Add(BundleKey(bundle)));
                int total = 0;
                for (int j = 0; j < bundle.Count; j++)
                {
                    QuestRewardItem item = bundle.ItemAt(j);
                    int kind = (int)item.Kind;
                    PureAssert.IsTrue(kind >= 0 && kind < Requirements.Length);
                    PureAssert.AreEqual(Requirements[kind], RimWorld17QuestRewardInjectorModel.RequiredDlc(item.Kind));
                    PureAssert.AreEqual(Requirements[kind], (QuestRewardDlc)mask & Requirements[kind]);
                    PureAssert.IsTrue(item.Value > 0 && item.Value <= offer.Budget);
                    total += item.Value;
                }
                PureAssert.AreEqual(total, bundle.TotalValue);
                PureAssert.IsTrue(total <= Budgets[tier]);
                PureAssert.AreEqual(Budgets[tier], total);
            }
        }

        private static string Redigest(string xml)
        {
            int start = xml.IndexOf("<offer ", StringComparison.Ordinal);
            int end = xml.IndexOf("</offer>", StringComparison.Ordinal) + "</offer>".Length;
            string payload = xml.Substring(start, end - start);
            string digest;
            using (SHA256 sha = SHA256.Create())
                digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
            int position = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
            return xml.Substring(0, position) + digest + xml.Substring(position + 64);
        }

        private static void Reject(string xml)
        {
            bool rejected = false;
            try { QuestRewardOfferXml.Deserialize(xml); }
            catch (FormatException) { rejected = true; }
            catch (ArgumentException) { rejected = true; }
            catch (XmlException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int m = 0; m < 16; m++)
                for (int t = 0; t < 4; t++)
                {
                    int mask = m, tier = t;
                    runner.Add("reward matrix " + mask + "/" + tier, delegate {
                        CheckOffer(mask, tier, 0);
                        CheckOffer(mask, tier, Int32.MinValue);
                        CheckOffer(mask, tier, Int32.MaxValue);
                        for (int seed = -8; seed <= 8; seed++) CheckOffer(mask, tier, seed);
                    });
                    runner.Add("reward deterministic " + mask + "/" + tier, delegate {
                        int seed = unchecked(mask * 1009 - tier * 17011);
                        string first = QuestRewardOfferXml.Serialize(Generate(mask, tier, seed));
                        Generate(15 - mask, 3 - tier, seed + 1);
                        PureAssert.AreEqual(first, QuestRewardOfferXml.Serialize(Generate(mask, tier, seed)));
                    });
                    runner.Add("reward XML round trip " + mask + "/" + tier, delegate {
                        QuestRewardOffer original = Generate(mask, tier, -123456789);
                        string xml = QuestRewardOfferXml.Serialize(original);
                        XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.LoadXml(xml);
                        PureAssert.AreEqual("questRewardSnapshot", document.DocumentElement.Name);
                        PureAssert.AreEqual(3, document.SelectNodes("/questRewardSnapshot/offer/bundle").Count);
                        PureAssert.AreEqual(6, document.SelectNodes("/questRewardSnapshot/offer/bundle/item").Count);
                        PureAssert.IsFalse(xml.ToLowerInvariant().Contains("anomaly"));
                        QuestRewardOffer restored = QuestRewardOfferXml.Deserialize(xml);
                        PureAssert.AreEqual(xml, QuestRewardOfferXml.Serialize(restored));
                        PureAssert.AreEqual(original.Culture, restored.Culture);
                        PureAssert.AreEqual(original.Tier, restored.Tier);
                        PureAssert.AreEqual(original.Dlc, restored.Dlc);
                        PureAssert.AreEqual(original.Seed, restored.Seed);
                        PureAssert.AreEqual(original.Budget, restored.Budget);
                    });
                }
            for (int c = 0; c < Cultures.Length; c++)
            {
                int culture = c;
                runner.Add("reward culture terminology " + culture, delegate {
                    PureAssert.AreEqual(Japanese[culture], RimWorld17QuestRewardInjectorModel.JapaneseCultureName(Cultures[culture]));
                    QuestRewardOffer offer = RimWorld17QuestRewardInjectorModel.Generate(Cultures[culture], QuestRewardTier.Early, QuestRewardDlc.None, 0);
                    PureAssert.AreEqual(Cultures[culture], QuestRewardOfferXml.Deserialize(QuestRewardOfferXml.Serialize(offer)).Culture);
                });
            }
            for (int k = 0; k < Requirements.Length; k++)
            {
                int kind = k;
                runner.Add("reward DLC requirement " + kind, delegate {
                    PureAssert.AreEqual(Requirements[kind], RimWorld17QuestRewardInjectorModel.RequiredDlc((QuestRewardKind)kind));
                });
            }
            runner.Add("reward rejects Anomaly and unknown flags", delegate {
                PureAssert.IsFalse(Enum.IsDefined(typeof(QuestRewardDlc), "Anomaly"));
                int[] invalid = { 16, 17, 31, 32, 255, -1, Int32.MinValue, Int32.MaxValue };
                foreach (int flags in invalid)
                {
                    int value = flags;
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17QuestRewardInjectorModel.Generate("starmound", QuestRewardTier.Early, (QuestRewardDlc)value, 0); });
                }
            });
            runner.Add("reward validates public arguments", delegate {
                PureAssert.Throws<ArgumentException>(delegate { RimWorld17QuestRewardInjectorModel.JapaneseCultureName(null); });
                PureAssert.Throws<ArgumentException>(delegate { RimWorld17QuestRewardInjectorModel.Generate("Starmound", QuestRewardTier.Early, QuestRewardDlc.None, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17QuestRewardInjectorModel.BudgetFor((QuestRewardTier)(-1)); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17QuestRewardInjectorModel.BudgetFor((QuestRewardTier)4); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17QuestRewardInjectorModel.RequiredDlc((QuestRewardKind)8); });
                PureAssert.Throws<ArgumentNullException>(delegate { QuestRewardOfferXml.Serialize(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { QuestRewardOfferXml.Deserialize(null); });
            });
            runner.Add("reward seed controls choices", delegate {
                HashSet<string> specials = new HashSet<string>();
                HashSet<QuestRewardKind> diplomatic = new HashSet<QuestRewardKind>();
                for (int seed = 0; seed < 256; seed++)
                {
                    QuestRewardOffer offer = Generate(15, 0, seed);
                    specials.Add(offer.BundleAt(2).ItemAt(0).Kind.ToString());
                    diplomatic.Add(offer.BundleAt(0).ItemAt(0).Kind);
                }
                PureAssert.AreEqual(4, specials.Count);
                PureAssert.IsTrue(diplomatic.Contains(QuestRewardKind.Goodwill));
                PureAssert.IsTrue(diplomatic.Contains(QuestRewardKind.RoyalFavor));
            });
            runner.Add("reward XML rejects tampering even with new digest", delegate {
                string xml = QuestRewardOfferXml.Serialize(Generate(0, 0, 42));
                string[] altered = {
                    xml.Replace("budget=\"600\"", "budget=\"601\""),
                    xml.Replace("value=\"240\"", "value=\"241\""),
                    xml.Replace("kind=\"TradeGoods\"", "kind=\"RoyalFavor\""),
                    xml.Replace("dlc=\"0\"", "dlc=\"16\""),
                    xml.Replace("<bundle>", "<bundle extra=\"1\">"),
                    xml.Replace("</offer>", "<unexpected /></offer>")
                };
                foreach (string modified in altered)
                {
                    PureAssert.AreNotEqual(xml, modified);
                    Reject(modified);
                    Reject(Redigest(modified));
                }
            });
            runner.Add("reward XML rejects malformed and noncanonical input", delegate {
                string xml = QuestRewardOfferXml.Serialize(Generate(0, 0, 42));
                Reject(xml.Replace("sha256=\"", "sha256=\"0"));
                Reject(xml.Replace("version=\"1\"", "version=\"2\""));
                Reject(xml.Replace("tier=\"0\"", "tier=\"00\""));
                Reject(xml.Replace("<bundle>", "\n<bundle>"));
                Reject(xml.Replace("<offer ", "<offer extra=\"1\" "));
                Reject(xml.Substring(0, xml.Length - 1));
                Reject("<!DOCTYPE questRewardSnapshot [<!ENTITY x 'a'>]><questRewardSnapshot>&x;</questRewardSnapshot>");
                Reject(new string('x', 16385));
            });
        }
    }
}
