using System;
using System.Text;
using System.Security.Cryptography;
using Inheritance.Colony;

// Offline model-level tests. SHA-256 is an integrity checksum, not authentication.
public static class Wave7AdversarialFuzz500Tests
{
    static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</winterFoodEnvelope>", StringComparison.Ordinal);
        byte[] bytes = Encoding.UTF8.GetBytes(xml.Substring(start, end - start));
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(bytes)) hash.Append(b.ToString("x2"));
        int digest = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, digest) + hash + xml.Substring(digest + 64);
    }

    public static int Main()
    {
        int passed = 0, failed = 0;
        for (int i = 0; i < 500; i++)
        {
            string id = "home" + i;
            string xml = new WinterFoodStockpileSafetyBufferModel(
                new WinterFoodSite[] { new WinterFoodSite(id, true, 100m, 1m) },
                new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" }).ToXml();
            string mutation;
            bool shouldAccept = false;
            switch (i % 10)
            {
                case 0: mutation = "<!DOCTYPE winterFoodEnvelope [<!ENTITY x 'x'>]>" + xml; break;
                case 1: mutation = xml.Replace(id, new string('x', 129 + i)); break;
                case 2: mutation = xml.Replace(id, id + "\u0001"); break;
                case 3: mutation = xml.Replace("stock=\"100\"", "stock=\"100,0\""); break;
                case 4:
                    int pos = xml.IndexOf("<site ", StringComparison.Ordinal);
                    int finish = xml.IndexOf(" />", pos, StringComparison.Ordinal) + 3;
                    mutation = Rehash(xml.Insert(finish, xml.Substring(pos, finish - pos)));
                    break;
                case 5: mutation = Rehash(xml.Replace("Royalty", "Anomaly")); break;
                case 6: mutation = xml.Replace("stock=\"100\"", "stock=\"101\""); break;
                case 7: mutation = Rehash(xml.Replace("stock=\"100\"", "stock=\"101\"")); shouldAccept = true; break;
                case 8: mutation = Rehash(xml.Replace("home=\"true\"", "home=\"TRUE\"")); break;
                default: mutation = Rehash(xml.Replace(id, " " + id)); break;
            }
            bool accepted;
            try { WinterFoodStockpileSafetyBufferModel.FromXml(mutation); accepted = true; }
            catch (Exception ex)
            {
                if (!(ex is ArgumentException) && !(ex is FormatException) && !(ex is System.Xml.XmlException) && !(ex is OverflowException))
                { Console.Error.WriteLine("Unexpected exception in case " + i + ": " + ex); failed++; continue; }
                accepted = false;
            }
            if (accepted == shouldAccept) passed++;
            else { failed++; Console.Error.WriteLine("Case " + i + ": accepted=" + accepted + ", expected=" + shouldAccept); }
        }
        Console.WriteLine("WinterFood only: passed=" + passed + " failed=" + failed + "; rehashed valid edits are accepted (checksum is not authentication). No Scribe runtime exercised.");
        return failed == 0 ? 0 : 1;
    }
}
