using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

public static class PrisonerParoleAndRansomOfferModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception e) { Check(e is ArgumentException || e is FormatException || e is XmlException || e is OverflowException, name + " " + e.GetType().Name); } }
    static PrisonerParoleAndRansomOfferModel Make(int r, int q, int g, int t, int o, int s, bool p, IEnumerable<string> d) { return new PrisonerParoleAndRansomOfferModel("p", "f", r, q, g, t, o, s, p, d); }
    static int Clamp(int v) { return Math.Max(0, Math.Min(100, v)); }
    static string Rehash(string xml) {
        int a = xml.IndexOf("<Offer", StringComparison.Ordinal), b = xml.LastIndexOf("</Snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(a, b-a); byte[] digest;
        using (SHA256 h = SHA256.Create()) digest = h.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder s = new StringBuilder(); foreach (byte x in digest) s.Append(x.ToString("x2"));
        return "<Snapshot digest=\"" + s + "\">" + payload + "</Snapshot>";
    }
    public static int Main() {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask=0; mask<16; mask++) for (int flag=0; flag<2; flag++) {
            List<string> d = new List<string>(); for (int i=0;i<4;i++) if ((mask & (1<<i)) != 0) d.Add(names[i]);
            bool p = flag == 1; PrisonerParoleAndRansomOfferModel m = Make(200,100,-20,40,3,60,p,d);
            Check(m.ReoffenseRisk == 25 + (p ? 10 : 0), "reoffense");
            Check(m.EscapeRisk == 19, "escape");
            Check(m.AcceptanceChance == Clamp(30+40-5+10-m.ReoffenseRisk/4), "acceptance");
            Check(m.GoodwillRecovery == (p ? 20 : 15), "recovery");
            string xml=m.ToXml(); PrisonerParoleAndRansomOfferModel round=PrisonerParoleAndRansomOfferModel.FromXml(xml);
            Check(round.ToXml()==xml && round.Digest()==m.Digest(), "round trip");
            Check(round.Dlcs.Count==d.Count, "dlc count");
        }
        PrisonerParoleAndRansomOfferModel low=Make(0,1,-100,100,0,100,false,new string[0]);
        Check(low.ReoffenseRisk==0 && low.EscapeRisk==0 && low.AcceptanceChance==30 && low.GoodwillRecovery==5, "lower bounds");
        PrisonerParoleAndRansomOfferModel high=Make(1000000,1,100,0,100,0,true,names);
        Check(high.ReoffenseRisk==100 && high.EscapeRisk==100 && high.AcceptanceChance==70 && high.GoodwillRecovery==0, "upper bounds");
        Reject(delegate { Make(-1,1,0,0,0,0,false,names); }, "ransom low");
        Reject(delegate { Make(1000001,1,0,0,0,0,false,names); }, "ransom high");
        Reject(delegate { Make(0,0,0,0,0,0,false,names); }, "requested low");
        Reject(delegate { Make(0,1000001,0,0,0,0,false,names); }, "requested high");
        Reject(delegate { Make(0,1,-101,0,0,0,false,names); }, "goodwill low");
        Reject(delegate { Make(0,1,101,0,0,0,false,names); }, "goodwill high");
        Reject(delegate { Make(0,1,0,-1,0,0,false,names); }, "trust low");
        Reject(delegate { Make(0,1,0,101,0,0,false,names); }, "trust high");
        Reject(delegate { Make(0,1,0,0,-1,0,false,names); }, "offenses low");
        Reject(delegate { Make(0,1,0,0,101,0,false,names); }, "offenses high");
        Reject(delegate { Make(0,1,0,0,0,-1,false,names); }, "security low");
        Reject(delegate { Make(0,1,0,0,0,101,false,names); }, "security high");
        Reject(delegate { Make(0,1,0,0,0,0,false,null); }, "null dlcs");
        Reject(delegate { Make(0,1,0,0,0,0,false,new string[] { "Anomaly" }); }, "unsupported dlc");
        Reject(delegate { Make(0,1,0,0,0,0,false,new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { new PrisonerParoleAndRansomOfferModel(null,"f",0,1,0,0,0,0,false,names); }, "null id");
        Reject(delegate { new PrisonerParoleAndRansomOfferModel("p"," ",0,1,0,0,0,0,false,names); }, "blank id");
        string good=Make(200,100,-20,40,3,60,true,names).ToXml();
        string[] mutations = { good.Replace("ransom=\"200\"", "ransom=\"-1\""), good.Replace("requested=\"100\"", "requested=\"0\""), good.Replace("trust=\"40\"", "trust=\"101\""), good.Replace("parole=\"true\"", "parole=\"maybe\""), good.Replace("<Dlc>Biotech</Dlc>", "<Dlc>Anomaly</Dlc>"), good.Replace("<Dlc>Biotech</Dlc>", "<Dlc extra=\"1\">Biotech</Dlc>"), good.Replace("<Dlc>Biotech</Dlc>", "<Other>Biotech</Other>"), good.Replace("<Dlc>Biotech</Dlc>", "<Dlc>Royalty</Dlc>"), good.Replace("security=\"60\"", "extra=\"60\"") };
        foreach (string mutation in mutations) { string forged=Rehash(mutation); Reject(delegate { PrisonerParoleAndRansomOfferModel.FromXml(forged); }, "rehashed invalid mutation"); }
        Reject(delegate { PrisonerParoleAndRansomOfferModel.FromXml(good.Replace("ransom=\"200\"", "ransom=\"201\"")); }, "digest mismatch");
        Reject(delegate { PrisonerParoleAndRansomOfferModel.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
