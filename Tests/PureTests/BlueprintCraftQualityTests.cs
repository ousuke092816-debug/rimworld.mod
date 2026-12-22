using System;
using System.Diagnostics;
using System.Globalization;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class BlueprintCraftQualityTests
    {
        private static readonly int[] Base = { 1800, 2200, 3600, 1800, 500, 90, 10 };
        private static long elapsedTicks;

        private static void Add(TestSuiteRunner runner, string name, Action action)
        {
            runner.Add("blueprint quality " + name, delegate {
                long start = Stopwatch.GetTimestamp();
                try { action(); }
                finally { elapsedTicks += Stopwatch.GetTimestamp() - start; }
            });
        }

        private static BlueprintCraftQualityModel Model(int skill, int tier, bool unlocked, int seed)
        { return new BlueprintCraftQualityModel("Culture_01", skill, tier, unlocked, seed); }

        private static void Distribution(int skill, int tier)
        {
            BlueprintCraftQualityModel model = Model(skill, tier, true, -123);
            int[] weights = model.GetWeights();
            float[] probabilities = model.GetProbabilities();
            PureAssert.AreEqual(7, weights.Length);
            PureAssert.AreEqual(7, probabilities.Length);
            int sum = 0;
            double probabilitySum = 0;
            int score = skill + 2 * (tier - 1);
            for (int quality = 0; quality < 7; quality++)
            {
                int expected = 0;
                for (int source = 0; source < 7; source++)
                {
                    int upperMass = Base[source] * (score % 8) / 8;
                    if (Math.Min(6, source + score / 8) == quality) expected += Base[source] - upperMass;
                    if (Math.Min(6, source + score / 8 + 1) == quality) expected += upperMass;
                }
                PureAssert.AreEqual(expected, weights[quality]);
                PureAssert.IsTrue(weights[quality] >= 0 && weights[quality] <= 10000);
                PureAssert.IsTrue(Math.Abs(probabilities[quality] - weights[quality] / 10000.0) < 0.0000001);
                sum += weights[quality];
                probabilitySum += probabilities[quality];
            }
            PureAssert.AreEqual(10000, sum);
            PureAssert.IsTrue(Math.Abs(probabilitySum - 1.0) < 0.0000001);
            weights[0] = -1;
            probabilities[0] = -1;
            PureAssert.IsTrue(model.GetWeights()[0] >= 0 && model.GetProbabilities()[0] >= 0);
        }

        private static void Improved(BlueprintCraftQualityModel before, BlueprintCraftQualityModel after)
        {
            int[] left = before.GetWeights();
            int[] right = after.GetWeights();
            int oldTail = 0, newTail = 0;
            for (int i = 6; i > 0; i--)
            {
                oldTail += left[i]; newTail += right[i];
                PureAssert.IsTrue(newTail >= oldTail);
            }
            PureAssert.IsTrue(after.Craft() >= before.Craft());
        }

        private static void RoundTrip(BlueprintCraftQualityModel state)
        {
            string xml = BlueprintCraftQualityXmlCodec.Write(state);
            BlueprintCraftQualityModel copy = BlueprintCraftQualityXmlCodec.Read(xml);
            PureAssert.AreEqual(state.BlueprintId, copy.BlueprintId);
            PureAssert.AreEqual(state.ArtisanSkill, copy.ArtisanSkill);
            PureAssert.AreEqual(state.WorkshopTier, copy.WorkshopTier);
            PureAssert.AreEqual(state.BlueprintUnlocked, copy.BlueprintUnlocked);
            PureAssert.AreEqual(state.Seed, copy.Seed);
            PureAssert.AreEqual(xml, BlueprintCraftQualityXmlCodec.Write(copy));
            PureAssert.AreEqual(BlueprintCraftQualityXmlCodec.StateDigest(state), BlueprintCraftQualityXmlCodec.StateDigest(copy));
            if (state.BlueprintUnlocked) PureAssert.AreEqual(state.Craft(), copy.Craft());
            else PureAssert.Throws<InvalidOperationException>(delegate { copy.Craft(); });
        }

        private static void RejectXml(string xml)
        {
            bool rejected = false;
            try { BlueprintCraftQualityXmlCodec.Read(xml); }
            catch (FormatException) { rejected = true; }
            catch (ArgumentException) { rejected = true; }
            catch (XmlException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int tier = 1; tier <= 3; tier++)
            for (int skill = 0; skill <= 20; skill++)
            {
                int s = skill, t = tier;
                Add(runner, "distribution skill " + s + " tier " + t, delegate { Distribution(s, t); });
                Add(runner, "lock and seed skill " + s + " tier " + t, delegate {
                    BlueprintCraftQualityModel locked = Model(s, t, false, -123);
                    BlueprintCraftQualityModel open = Model(s, t, true, -123);
                    PureAssert.AreEqual(open.GetWeights()[3], locked.GetWeights()[3]);
                    PureAssert.Throws<InvalidOperationException>(delegate { locked.Craft(); });
                    PureAssert.AreEqual(open.Craft(), open.Craft());
                    PureAssert.AreEqual(open.Craft(), Model(s, t, true, -123).Craft());
                });
                Add(runner, "XML round trip skill " + s + " tier " + t, delegate {
                    RoundTrip(Model(s, t, (s + t) % 2 == 0, s * 100 + t));
                });
                if (s < 20)
                    Add(runner, "skill monotonic " + s + " tier " + t, delegate {
                        int[] seeds = { Int32.MinValue, -123, 0, 1, Int32.MaxValue };
                        foreach (int seed in seeds) Improved(Model(s, t, true, seed), Model(s + 1, t, true, seed));
                    });
                if (t < 3)
                    Add(runner, "workshop monotonic skill " + s + " tier " + t, delegate {
                        Improved(Model(s, t, true, -123), Model(s, t + 1, true, -123));
                    });
            }

            int[] seedsForVector = { 0, 1, -1, Int32.MaxValue, Int32.MinValue };
            BlueprintCraftQuality[] results = { BlueprintCraftQuality.Poor, BlueprintCraftQuality.Poor, BlueprintCraftQuality.Normal, BlueprintCraftQuality.Masterwork, BlueprintCraftQuality.Normal };
            for (int i = 0; i < seedsForVector.Length; i++)
            {
                int seed = seedsForVector[i]; BlueprintCraftQuality expected = results[i];
                Add(runner, "fixed seed " + seed, delegate { PureAssert.AreEqual(expected, Model(0, 1, true, seed).Craft()); });
                Add(runner, "XML signed seed " + seed, delegate { RoundTrip(Model(20, 3, true, seed)); });
            }
            Add(runner, "all qualities reachable", delegate {
                bool[] seen = new bool[7];
                for (int seed = 0; seed < 20000; seed++) seen[(int)Model(0, 1, true, seed).Craft()] = true;
                foreach (bool reached in seen) PureAssert.IsTrue(reached);
            });
            Add(runner, "ID boundaries", delegate {
                RoundTrip(new BlueprintCraftQualityModel("a", 0, 1, false, 0));
                RoundTrip(new BlueprintCraftQualityModel(new String('Z', 128), 20, 3, true, Int32.MinValue));
                RoundTrip(new BlueprintCraftQualityModel("Az09_.-", 4, 2, true, 0));
            });
            Add(runner, "constructor invalid inputs", delegate {
                PureAssert.Throws<ArgumentException>(delegate { new BlueprintCraftQualityModel(null, 0, 1, true, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new BlueprintCraftQualityModel("", 0, 1, true, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new BlueprintCraftQualityModel(new String('a', 129), 0, 1, true, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new BlueprintCraftQualityModel("bad id", 0, 1, true, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new BlueprintCraftQualityModel("é", 0, 1, true, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model(-1, 1, true, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model(21, 1, true, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model(0, 0, true, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model(0, 4, true, 0); });
            });
            Add(runner, "codec null arguments", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { BlueprintCraftQualityXmlCodec.Read(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { BlueprintCraftQualityXmlCodec.Write(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { BlueprintCraftQualityXmlCodec.StateDigest(null); });
            });
            Add(runner, "culture invariant XML", delegate {
                CultureInfo previous = CultureInfo.CurrentCulture;
                try {
                    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
                    RoundTrip(Model(19, 2, true, -123));
                    PureAssert.IsTrue(BlueprintCraftQualityXmlCodec.Write(Model(19, 2, true, -123)).Contains("seed=\"-123\""));
                } finally { CultureInfo.CurrentCulture = previous; }
            });

            string good = BlueprintCraftQualityXmlCodec.Write(Model(10, 2, false, -123));
            string digest = BlueprintCraftQualityXmlCodec.StateDigest(Model(10, 2, false, -123));
            string[] mutations = {
                good.Replace("BlueprintCraftQuality", "Other"),
                good.Replace("version=\"1\"", "version=\"2\""),
                good.Replace("version=\"1\" ", ""),
                good.Replace("blueprint=\"Culture_01\"", "blueprint=\"Culture_02\""),
                good.Replace("blueprint=\"Culture_01\"", "blueprint=\"\""),
                good.Replace("blueprint=\"Culture_01\"", "blueprint=\"bad id\""),
                good.Replace("skill=\"10\"", "skill=\"11\""),
                good.Replace("skill=\"10\"", "skill=\"-1\""),
                good.Replace("skill=\"10\"", "skill=\"21\""),
                good.Replace("skill=\"10\"", "skill=\"ten\""),
                good.Replace("skill=\"10\"", "skill=\"010\""),
                good.Replace("workshop=\"2\"", "workshop=\"3\""),
                good.Replace("workshop=\"2\"", "workshop=\"0\""),
                good.Replace("workshop=\"2\"", "workshop=\"4\""),
                good.Replace("workshop=\"2\"", "workshop=\"x\""),
                good.Replace("unlocked=\"false\"", "unlocked=\"true\""),
                good.Replace("unlocked=\"false\"", "unlocked=\"False\""),
                good.Replace("seed=\"-123\"", "seed=\"-122\""),
                good.Replace("seed=\"-123\"", "seed=\"2147483648\""),
                good.Replace("seed=\"-123\"", "seed=\" -123\""),
                good.Replace(digest, new String('0', 64)),
                good.Replace(digest, digest.ToUpperInvariant()),
                good.Replace(" digest=\"" + digest + "\"", ""),
                good.Replace(" />", " extra=\"x\" />"),
                good.Replace(" />", "><child /></BlueprintCraftQuality>"),
                good.Replace(" />", ">text</BlueprintCraftQuality>"),
                good.Replace(" />", "></BlueprintCraftQuality>"),
                good + " ",
                "<?xml version=\"1.0\"?>" + good,
                "<!--comment-->" + good,
                good.Replace("version=\"1\"", "version=\"1\" version=\"1\""),
                "<!DOCTYPE BlueprintCraftQuality [<!ENTITY x 'value'>]>" + good,
                new String('x', 4097),
                "<BlueprintCraftQuality"
            };
            for (int i = 0; i < mutations.Length; i++)
            {
                int index = i; string mutation = mutations[i];
                Add(runner, "XML tamper " + index, delegate { PureAssert.AreNotEqual(good, mutation); RejectXml(mutation); });
            }
            runner.Add("blueprint quality measured execution time", delegate {
                Console.WriteLine("Blueprint quality test body time: {0:F2} ms", elapsedTicks * 1000.0 / Stopwatch.Frequency);
            });
        }
    }
}
