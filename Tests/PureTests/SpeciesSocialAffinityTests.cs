using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class SpeciesSocialAffinityTests
    {
        private static readonly string[] Species = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Xenos = { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark", "INH_Xeno_FrontierExplorer", "INH_Xeno_HeavyArtificer", "INH_Xeno_FortressArtificer", "INH_Xeno_BioPurifier", "INH_Xeno_HorizonPathfinder", "INH_Xeno_SphereArbiter", "INH_Xeno_CataclysmVanguard", "INH_Xeno_DeepArchiveSage", "INH_Xeno_ThermalColossus", "INH_Xeno_TideStrider" };
        private static readonly int[,] Baseline = {
            { 70, 58, 64, 52, 55, 50 }, { 58, 70, 54, 55, 64, 57 },
            { 64, 54, 70, 58, 50, 53 }, { 52, 55, 58, 70, 51, 64 },
            { 55, 64, 50, 51, 70, 62 }, { 50, 57, 53, 64, 62, 70 }
        };
        private static long elapsedTicks;

        private static void Add(TestSuiteRunner runner, string name, Action body)
        {
            runner.Add("social affinity " + name, delegate {
                long start = Stopwatch.GetTimestamp();
                try { body(); }
                finally { elapsedTicks += Stopwatch.GetTimestamp() - start; }
            });
        }

        private static void Reject(string xml)
        {
            try { SpeciesSocialAffinityXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Invalid XML was accepted");
        }

        private static void RoundTrip(SpeciesSocialAffinityModel model)
        {
            string xml = SpeciesSocialAffinityXmlCodec.Serialize(model);
            SpeciesSocialAffinityModel copy = SpeciesSocialAffinityXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(model.Day, copy.Day);
            PureAssert.AreEqual(xml, SpeciesSocialAffinityXmlCodec.Serialize(copy));
            PureAssert.AreEqual(SpeciesSocialAffinityXmlCodec.StateDigest(model), SpeciesSocialAffinityXmlCodec.StateDigest(copy));
            for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++)
                PureAssert.AreEqual(model.Harmony(Species[a], Species[b]), copy.Harmony(Species[a], Species[b]));
        }

        public static void Register(TestSuiteRunner runner)
        {
            Add(runner, "catalog exact identifiers", delegate {
                PureAssert.AreEqual(6, SpeciesSocialAffinityModel.Species.Count);
                PureAssert.AreEqual(16, SpeciesSocialAffinityModel.Xenotypes.Count);
                for (int i = 0; i < 6; i++) PureAssert.AreEqual(Species[i], SpeciesSocialAffinityModel.Species[i]);
                for (int i = 0; i < 16; i++) PureAssert.AreEqual(Xenos[i], SpeciesSocialAffinityModel.Xenotypes[i]);
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<string>)SpeciesSocialAffinityModel.Species)[0] = "changed"; });
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<string>)SpeciesSocialAffinityModel.Xenotypes)[0] = "changed"; });
            });

            for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++)
            {
                int x = a, y = b;
                Add(runner, "baseline and symmetry " + x + "/" + y, delegate {
                    var model = new SpeciesSocialAffinityModel();
                    PureAssert.AreEqual(Baseline[x, y], SpeciesSocialAffinityModel.BaselineAffinity(Species[x], Species[y]));
                    PureAssert.AreEqual(Baseline[x, y], model.Harmony(Species[x], Species[y]));
                    PureAssert.AreEqual(model.Harmony(Species[x], Species[y]), model.Harmony(Species[y], Species[x]));
                    model.Apply(Species[y], Species[x], SocialActivity.SharedFestival);
                    PureAssert.AreEqual(Baseline[x, y] + 8, model.Harmony(Species[x], Species[y]));
                    PureAssert.AreEqual(model.Harmony(Species[x], Species[y]), model.Harmony(Species[y], Species[x]));
                });
                Add(runner, "friction floor and recovery " + x + "/" + y, delegate {
                    var model = new SpeciesSocialAffinityModel();
                    for (int i = 0; i < 20; i++) model.Apply(Species[x], Species[y], SocialActivity.Friction);
                    PureAssert.AreEqual(20, model.Harmony(Species[y], Species[x]));
                    for (int day = 1; day <= 55; day++) {
                        model.AdvanceDays(1);
                        PureAssert.AreEqual(Math.Min(Baseline[x, y], 20 + day), model.Harmony(Species[x], Species[y]));
                    }
                    PureAssert.AreEqual(55, model.Day);
                });
                Add(runner, "festival mitigation curve " + x + "/" + y, delegate {
                    var model = new SpeciesSocialAffinityModel();
                    int expected = Baseline[x, y];
                    for (int i = 0; i < 7; i++) {
                        model.Apply(Species[x], Species[y], SocialActivity.Friction);
                        expected = Math.Max(20, expected - 10);
                        PureAssert.AreEqual(expected, model.Harmony(Species[x], Species[y]));
                        model.Apply(Species[y], Species[x], SocialActivity.SharedFestival);
                        expected = Math.Min(100, expected + 8);
                        PureAssert.AreEqual(expected, model.Harmony(Species[x], Species[y]));
                    }
                    for (int i = 0; i < 20; i++) model.Apply(Species[x], Species[y], SocialActivity.SharedFestival);
                    PureAssert.AreEqual(100, model.Harmony(Species[x], Species[y]));
                    PureAssert.AreEqual(100, model.Compatibility(Species[x], Xenos[0], Species[y], Xenos[0]));
                    model.AdvanceDays(1);
                    PureAssert.AreEqual(99, model.Harmony(Species[x], Species[y]));
                    model.AdvanceDays(100);
                    PureAssert.AreEqual(Baseline[x, y], model.Harmony(Species[x], Species[y]));
                });
            }

            for (int i = 0; i < 16; i++)
            {
                int x = i;
                Add(runner, "all species and xenotype compatibility " + x, delegate {
                    var model = new SpeciesSocialAffinityModel();
                    for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++) for (int y = 0; y < 16; y++) {
                        int expected = Baseline[a, b] + (x == y ? 2 : 0);
                        int value = model.Compatibility(Species[a], Xenos[x], Species[b], Xenos[y]);
                        PureAssert.AreEqual(expected, value);
                        PureAssert.IsTrue(value >= 20 && value <= 100);
                        PureAssert.AreEqual(value, model.Compatibility(Species[b], Xenos[y], Species[a], Xenos[x]));
                    }
                });
            }

            for (int a = 0; a < 6; a++) for (int b = a; b < 6; b++)
            {
                int x = a, y = b;
                Add(runner, "XML round trip pair " + x + "/" + y, delegate {
                    var model = new SpeciesSocialAffinityModel();
                    model.Apply(Species[x], Species[y], SocialActivity.Friction);
                    model.AdvanceDays(x + y);
                    model.Apply(Species[y], Species[x], SocialActivity.JointWork);
                    RoundTrip(model);
                });
            }

            Add(runner, "event independence and joint work", delegate {
                var model = new SpeciesSocialAffinityModel();
                model.Apply(Species[1], Species[0], SocialActivity.JointWork);
                PureAssert.AreEqual(62, model.Harmony(Species[0], Species[1]));
                PureAssert.AreEqual(64, model.Harmony(Species[0], Species[2]));
                model.AdvanceDays(2);
                PureAssert.AreEqual(60, model.Harmony(Species[0], Species[1]));
                model.AdvanceDays(0);
                PureAssert.AreEqual(60, model.Harmony(Species[0], Species[1]));
            });
            Add(runner, "deterministic state and independent reload", delegate {
                var left = new SpeciesSocialAffinityModel(); var right = new SpeciesSocialAffinityModel();
                for (int i = 0; i < 60; i++) {
                    int a = i % 6, b = (i * 5 + 1) % 6;
                    SocialActivity activity = (SocialActivity)(i % 3);
                    left.Apply(Species[a], Species[b], activity);
                    right.Apply(Species[b], Species[a], activity);
                    if (i % 7 == 0) { left.AdvanceDays(2); right.AdvanceDays(2); }
                }
                string xml = SpeciesSocialAffinityXmlCodec.Serialize(left);
                PureAssert.AreEqual(xml, SpeciesSocialAffinityXmlCodec.Serialize(right));
                SpeciesSocialAffinityModel copy = SpeciesSocialAffinityXmlCodec.Deserialize(xml);
                copy.Apply(Species[0], Species[0], SocialActivity.Friction);
                PureAssert.AreEqual(xml, SpeciesSocialAffinityXmlCodec.Serialize(left));
                PureAssert.AreNotEqual(xml, SpeciesSocialAffinityXmlCodec.Serialize(copy));
                RoundTrip(left);
            });
            Add(runner, "population weighted pairs and duplicate groups", delegate {
                var model = new SpeciesSocialAffinityModel();
                var groups = new List<SocialPopulation> { new SocialPopulation(Species[0], Xenos[0], 2), new SocialPopulation(Species[1], Xenos[1], 1) };
                PureAssert.AreEqual((72 + 58 + 58) / 3, model.PopulationHarmony(groups));
                var split = new List<SocialPopulation> { new SocialPopulation(Species[1], Xenos[1], 1), new SocialPopulation(Species[0], Xenos[0], 1), new SocialPopulation(Species[0], Xenos[0], 1) };
                PureAssert.AreEqual(model.PopulationHarmony(groups), model.PopulationHarmony(split));
                PureAssert.AreEqual(72, model.PopulationHarmony(new[] { new SocialPopulation(Species[0], Xenos[0], 10000) }));
                PureAssert.AreEqual(60, model.PopulationHarmony(new[] { new SocialPopulation(Species[0], Xenos[0], 1), new SocialPopulation(Species[1], Xenos[0], 1) }));
            });
            Add(runner, "invalid inputs and day overflow", delegate {
                var model = new SpeciesSocialAffinityModel();
                PureAssert.Throws<ArgumentNullException>(delegate { model.Harmony(null, Species[0]); });
                PureAssert.Throws<ArgumentException>(delegate { model.Harmony("Starmound", Species[0]); });
                PureAssert.Throws<ArgumentException>(delegate { model.Compatibility(Species[0], "unknown", Species[1], Xenos[0]); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new SocialPopulation(Species[0], Xenos[0], 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new SocialPopulation(Species[0], Xenos[0], 10001); });
                PureAssert.Throws<ArgumentException>(delegate { model.PopulationHarmony(new SocialPopulation[0]); });
                PureAssert.Throws<ArgumentException>(delegate { model.PopulationHarmony(new[] { new SocialPopulation(Species[0], Xenos[0], 1) }); });
                PureAssert.Throws<ArgumentException>(delegate { model.PopulationHarmony(new SocialPopulation[] { null }); });
                PureAssert.Throws<ArgumentException>(delegate { model.PopulationHarmony(new[] { new SocialPopulation(Species[0], Xenos[0], 10000), new SocialPopulation(Species[1], Xenos[0], 1) }); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { model.Apply(Species[0], Species[1], (SocialActivity)99); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { model.AdvanceDays(-1); });
                model.AdvanceDays(Int32.MaxValue);
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { model.AdvanceDays(1); });
                PureAssert.AreEqual(Int32.MaxValue, model.Day);
                RoundTrip(model);
            });
            Add(runner, "XML culture invariant and nulls", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { SpeciesSocialAffinityXmlCodec.Serialize(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { SpeciesSocialAffinityXmlCodec.StateDigest(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { SpeciesSocialAffinityXmlCodec.Deserialize(null); });
                CultureInfo before = CultureInfo.CurrentCulture;
                try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA"); var model = new SpeciesSocialAffinityModel(); model.AdvanceDays(123); RoundTrip(model); }
                finally { CultureInfo.CurrentCulture = before; }
            });

            string good = SpeciesSocialAffinityXmlCodec.Serialize(new SpeciesSocialAffinityModel());
            string digest = SpeciesSocialAffinityXmlCodec.StateDigest(new SpeciesSocialAffinityModel());
            string first = "<pair a=\"0\" b=\"0\" value=\"70\" />";
            string second = "<pair a=\"0\" b=\"1\" value=\"58\" />";
            string[] mutations = {
                good.Replace("speciesSocialAffinity", "other"),
                good.Replace("version=\"1\"", "version=\"2\""),
                good.Replace(" version=\"1\"", ""),
                good.Replace("day=\"0\"", "day=\"1\""),
                good.Replace("day=\"0\"", "day=\"-1\""),
                good.Replace("day=\"0\"", "day=\"00\""),
                good.Replace("day=\"0\"", "day=\"2147483648\""),
                good.Replace("day=\"0\"", "day=\"x\""),
                good.Replace(" day=\"0\"", ""),
                good.Replace(digest, new String('0', 64)),
                good.Replace(digest, digest.ToUpperInvariant()),
                good.Replace(" digest=\"" + digest + "\"", ""),
                good.Replace(first, ""),
                good.Replace(first, first + first),
                good.Replace(first + second, second + first),
                good.Replace(first, first.Replace("a=\"0\"", "a=\"1\"")),
                good.Replace(first, first.Replace("b=\"0\"", "b=\"6\"")),
                good.Replace(first, first.Replace("value=\"70\"", "value=\"71\"")),
                good.Replace(first, first.Replace("value=\"70\"", "value=\"19\"")),
                good.Replace(first, first.Replace("value=\"70\"", "value=\"101\"")),
                good.Replace(first, first.Replace("value=\"70\"", "value=\"070\"")),
                good.Replace(first, first.Replace("value=\"70\"", "value=\"-1\"")),
                good.Replace(first, first.Replace("value=\"70\"", "value=\"x\"")),
                good.Replace(first, first.Replace(" value=\"70\"", "")),
                good.Replace(first, first.Replace(" />", " extra=\"1\" />")),
                good.Replace(first, first.Replace(" />", "><child /></pair>")),
                good.Replace(first, first.Replace(" />", ">text</pair>")),
                good.Replace(first, first.Replace(" />", "></pair>")),
                good.Replace("version=\"1\"", "version=\"1\" extra=\"1\""),
                good.Replace(first, " " + first),
                good.Replace(first, "<!-- comment -->" + first),
                good + " ",
                "<?xml version=\"1.0\"?>" + good,
                "<!DOCTYPE speciesSocialAffinity [<!ENTITY x 'test'>]>" + good,
                new String('x', 16001),
                "<speciesSocialAffinity"
            };
            for (int i = 0; i < mutations.Length; i++) {
                int index = i; string mutation = mutations[i];
                Add(runner, "XML rejects tamper " + index, delegate { PureAssert.AreNotEqual(good, mutation); Reject(mutation); });
            }
            runner.Add("social affinity measured test body time", delegate {
                Console.WriteLine("Social affinity test body time: {0:F2} ms", elapsedTicks * 1000.0 / Stopwatch.Frequency);
            });
        }
    }
}
