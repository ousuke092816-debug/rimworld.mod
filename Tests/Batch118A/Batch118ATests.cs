using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

internal static class Batch118ATests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Throws(Action action, string message)
    {
        checks++; try { action(); } catch (Exception e) { if (e is ArgumentException || e is InvalidOperationException || e is FormatException || e is System.Xml.XmlException) return; throw; }
        throw new Exception(message);
    }
    private static EducationLearner Person(string id, int age, bool food, bool safe, int learning, int tier, string tutor)
    { return new EducationLearner(id, age, food, safe, learning, tier, tutor); }
    private static DelegatedEducationAndChildcareModel Model(bool active, params EducationLearner[] people)
    { return new DelegatedEducationAndChildcareModel(active, new EducationTutor[] { new EducationTutor("tutor", 25) }, people); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<education", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        byte[] digest; using (SHA256 sha = SHA256.Create()) digest = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder(); foreach (byte b in digest) hex.Append(b.ToString("x2"));
        return "<snapshot sha256=\"" + hex + "\">" + payload + "</snapshot>";
    }
    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        int[] ages = { 0, 2, 3, 12, 13, 17, 18, 200 };
        EducationAgeStage[] stages = { EducationAgeStage.Baby, EducationAgeStage.Baby, EducationAgeStage.Child, EducationAgeStage.Child, EducationAgeStage.Teen, EducationAgeStage.Teen, EducationAgeStage.Adult, EducationAgeStage.Adult };
        for (int i = 0; i < ages.Length; i++) Check(Person("p", ages[i], true, true, 0, 0, null).Stage == stages[i], "age boundary");
        Throws(delegate { Person("p", -1, true, true, 0, 0, null); }, "negative age");
        Throws(delegate { Person("p", 201, true, true, 0, 0, null); }, "age limit");
        Throws(delegate { new EducationTutor("tutor", 17); }, "minor tutor");
        Throws(delegate { Person("bad-id", 5, true, true, 0, 0, null); }, "invalid ID");
        Throws(delegate { Person("p", 2, true, true, 0, 0, "tutor"); }, "baby lesson");
        Throws(delegate { Person("p", 2, true, true, 0, 1, null); }, "baby milestone");
        Check(Person("p", 18, true, true, 0, 8, null).TraitMilestones == 3, "adult retains youth milestones");
        Throws(delegate { Person("p", 5, true, true, 101, 0, null); }, "learning bounds");
        Throws(delegate { Person("p", 5, true, true, 0, 9, null); }, "tier bounds");
        Throws(delegate { Model(false, Person("p", 17, true, true, 0, 0, null)); }, "DLC gate");
        DelegatedEducationAndChildcareModel adult = Model(false, Person("apprentice", 18, true, true, 97, 0, "tutor"));
        Check(adult.AdjustLearning("apprentice", 30).Learners[0].Learning == 100, "adult fallback and cap");
        Throws(delegate { adult.RecordGrowthMoment("apprentice", 1); }, "adult growth");
        EducationLearner a = Person("a", 3, true, true, 50, 0, "tutor");
        EducationLearner b = Person("b", 12, true, true, 10, 0, "tutor");
        EducationLearner c = Person("c", 17, true, true, 10, 0, "tutor");
        DelegatedEducationAndChildcareModel model = Model(true, c, a, b);
        Check(model.Learners[0].Id == "a", "ordinal ordering");
        Throws(delegate { Model(true, a, b, c, Person("d", 18, true, true, 0, 0, "tutor")); }, "workload cap");
        Throws(delegate { Model(true, a, a); }, "duplicate learner");
        Throws(delegate { Model(true, Person("tutor", 18, true, true, 0, 0, null)); }, "identity conflict");
        Throws(delegate { Model(true, Person("a", 3, true, true, 0, 0, "unknown")); }, "unknown tutor");
        DelegatedEducationAndChildcareModel updated = model.AdjustLearning("a", 60);
        Check(updated.Learners[0].Learning == 100 && model.Learners[0].Learning == 50, "immutable and capped");
        Check(model.AdjustLearning("a", -100).Learners[0].Learning == 0, "lower clamp");
        for (int tier = 0; tier <= 8; tier++)
        {
            EducationLearner p = model.RecordGrowthMoment("a", tier).Learners[0];
            Check(p.GrowthTier == tier && p.TraitMilestones == (tier >= 3 ? 1 : 0) + (tier >= 5 ? 1 : 0) + (tier >= 7 ? 1 : 0) && p.PassionMilestones == tier / 2, "milestones");
        }
        DelegatedEducationAndChildcareModel growth = model.RecordGrowthMoment("a", 8);
        Check(growth.RecordGrowthMoment("a", 8).Learners[0].TraitMilestones == 3, "idempotent growth");
        Throws(delegate { growth.RecordGrowthMoment("a", 7); }, "tier rollback");
        Throws(delegate { growth.RecordGrowthMoment("a", 9); }, "tier overflow");
        DelegatedEducationAndChildcareModel insecure = Model(true, a, Person("baby", 0, false, true, 0, 0, null));
        Check(!insecure.YouthCareSecure, "care observation");
        Throws(delegate { insecure.AdjustLearning("a", 1); }, "food prioritized");
        Throws(delegate { insecure.RecordGrowthMoment("a", 1); }, "growth blocked by food");
        Check(insecure.AdjustLearning("a", -1).Learners[0].Learning == 49, "learning loss allowed");
        DelegatedEducationAndChildcareModel unsafeModel = Model(true, a, Person("b", 9, true, false, 0, 0, null));
        Throws(delegate { unsafeModel.AdjustLearning("a", 1); }, "safety prioritized");
        Throws(delegate { Model(true, Person("a", 3, true, true, 0, 0, null)).AdjustLearning("a", 1); }, "requires tutor");
        Throws(delegate { Model(false, Person("a", 18, false, true, 0, 0, "tutor")).AdjustLearning("a", 1); }, "adult care");
        string xml = DelegatedEducationAndChildcareXmlCodec.Encode(model);
        Check(DelegatedEducationAndChildcareXmlCodec.Encode(DelegatedEducationAndChildcareXmlCodec.Decode(xml)) == xml, "round trip");
        Check(Rehash(xml) == xml, "independent digest");
        Check(DelegatedEducationAndChildcareXmlCodec.Encode(Model(true, b, c, a)) == xml, "deterministic order");
        Check(DelegatedEducationAndChildcareXmlCodec.Decode(DelegatedEducationAndChildcareXmlCodec.Encode(adult)).BiotechActive == false, "inactive round trip");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(xml.Replace("learning=\"50\"", "learning=\"51\"")); }, "digest detects modification");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(xml.Replace("<education", "<education extra=\"x\"")); }, "unknown field");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(Rehash(xml.Replace("<education", "<education extra=\"x\""))); }, "rehashed unknown field");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(Rehash(xml.Replace("learning=\"50\"", "learning=\"101\""))); }, "rehashed invalid learning");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(Rehash(xml.Replace("biotech=\"true\"", "biotech=\"false\""))); }, "rehashed DLC gate");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(xml.Replace("</snapshot>", "<!--x--></snapshot>")); }, "unknown node");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD rejected");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version rejected");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(xml.Replace("sha256=\"", "sha256=\"0")); }, "digest length");
        Throws(delegate { DelegatedEducationAndChildcareXmlCodec.Decode(xml + " "); }, "noncanonical trailing whitespace");
        watch.Stop(); Console.WriteLine("Batch 118A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
    }
}
