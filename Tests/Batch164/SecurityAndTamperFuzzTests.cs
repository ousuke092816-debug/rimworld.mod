using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;
using Inheritance.Colony;

// Frozen XML emitted by the 19 models in TwentyYearGrandCampaignStressTests.
// Reproduce with work/batch164b-collect.ps1; compressed literals keep the suite standalone.
public static class SecurityAndTamperFuzzTests
{
    private const int Seed = 1642026;
    private static int passed, failed;
    private static readonly string Excluded = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private sealed class Fixture
    {
        public string Name, Encoded, Tag, Attribute;
        public Fixture(string name, string encoded, string tag, string attribute)
        { Name = name; Encoded = encoded; Tag = tag; Attribute = attribute; }
    }

    private static List<Fixture> Fixtures()
    {
        List<Fixture> items = new List<Fixture>();
        items.Add(new Fixture("arsenal", "H4sIAAAAAAAEAL2Z4W6bMBDHXwXxAGuAQFppqdR0TdJp3abQLR+rA1/AirGRMc3y9nMbIF2C0qIFf4iEHf787nzn8yE+gyyQA7OeURZU8LHt2FaRgusHY3s0CkbRKAIydBwYupGL3hXAJQQu8dxo4AaEXPreaHDpAPGI5wyiFYzQJ4FDrgLX9+3rz4TFFocMx/aECoVxalsXb2fvCQomku3B9A+yLQo8nF2ILTC1m6UKM4sS/YTv86ebPH+aCpngjcyEtK1YFEp7MrAtAhkkWqovU6qK14tciggiyqjavo7jbcx2t0jg1c2lqv73T9AeoFibgN1LwZVEvBWgTPLmQhATvHC9zUCuTblX4WYiSRgWRogKdGKWnBjLz4b4AFwxNIF8pAQl5clECGVkVWugqbxZ6qdhLMWGmyfOkWW9E2WcVmWUP1NmDjctJYe4/yRtgDPkKEEZ2IoNMkwpMrIEZmZd6xI+wf4r+FveFLmhQNbEmf7xVJSFWexvAxXghVcdVhO9rqlJ4FTqlsskMKSJ7kNNEh/FBs1UgP35r6Mo5DfIcsNcPaLPhuJZQxeYA5UGM7cGhwoZGiu1Td8DBeVGiT9LSVfUUA7X0AXE/b/0vAWGCBtTsdw3XFMmDLUHe6axpd0jHyEy8HbwL3MJKk6VieK7xOZNvWxNIMetae4h7ZPf8LxW3uAEL0yFSsrWatAV6QTvM5tuj4nNmbCu+3FsmCO0xrKH5a3O7gVdtedtV+Tw48xwI2RrN92Hm/VZdqcbhtl5Qup14c4hy9o3aA/e1qV+DjIX4izOdqDqeoTyK7b28523jfc+d18JJ2JzlsA6XaA97tboJXOsNeUa/KB7ML1DM1SSxmP7VuP0iPIdM4M/u4vTqi95UYmGlWb4nuRutaIx1U3ntlI2tCPl4sUP0tnGQ9lHjDzU/IeVr+PazKAmHpt5k+cgkXV270jXwdYj7a9dglRCvxL6R8JJSRnRe7GztcfCDuYei0/Ze1F9K7n+C/oEl/o1GQAA", "arsenal", "version"));
        items.Add(new Fixture("atlas", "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", "Asset", "width"));
        items.Add(new Fixture("backstory", "H4sIAAAAAAAEALWY0Y6iMBSGX4XwAg4CiomaTNzsZC4m2cRJ5nJzbKs21taUw0x8+y0oZi2OZUx7Jwf+//PIx4VMidofAPmKC47HqNzCMB/N4mT1lI0ymqfDPEvTgiQkz4siySBLh8PJGJJJkmYFZSP2lJBizNbjPIfVhBYZYfUwnk8JIAi1qVj0yXTJlTStZlyi0seIVAIrzWbxb6U3LI60EubgWSMvQcZRibCpj6m5bKsUNTm1XpcMo3LHhZjFCw1r5HITR58gKnNpHkeD+XTQtP8MsthyQftB0t6QX/wg1B6wxypLRTiIBxbpML7fxGL03+OlAk17LPHGBGMP7HDd//0C1/13v/+rVhI1Cy6Vi+PLK5sTSC0nxo9dNiaAYPcRXhxb7o570LvQijkwvgyzMIEEc1H8+GVRAuh1l+DHLgS9V5Wkwf1ygbwZZoNCOebkeLLM5oTw7D7Di2nvnDLd3MWwork4vjyzOYE0c2L8WGZjAkh2H+HFsY8tR0a0+pKhLXOTfHnWJQUyrQfIj2tdUADbXJDHfEMNHCNOTR4OsBKsOdsE32FTthXPku9BlKbawJrLP5Te/W3Hp8Y2dCtfu4ScdAraubNhoWSJuiJo/gzbLVfnejSpXS1rp+Q0dudb2+2Cy1PganiVyIRgBCtjmNVydc7Z9MYoJ92SdtwjX6vRSTe+OLNc3vgVzlNn+o8AiR2hzlNnemlEv3UPLnN3w+n5tvPnp95KDy7vY+rP/7/0mf8Dn2qJxwQSAAA=", "catalogue", "version"));
        items.Add(new Fixture("chronicle", "H4sIAAAAAAAEAIWQQQqDMBRErxJygZo0/kRQoWfoosuSxK9+0CiJir19LZQu624YHjPDlL6PUyA/INswJppCxQVnU6SODjnSjs0z0X5YMwYKXcWXuCJnqbcyh4qD88pgYUQLYByA1LpVXugMrZbmqo0pCgHeWAAlnMqdK7QB6WSmG53nLa/LFtNCmx3YC22seHaEo02fJfc5HpWcXf5C6zhiPIFu67KO4QR6UFi+SZffL/UbBnMpTSMBAAA=", "chronicle", "version"));
        items.Add(new Fixture("council", "H4sIAAAAAAAEAKWSwY6DIBCGX4XwAgVF0EQ9NtlzN9kzwmhJWzDAuvHtl1r2bONy+YbwzzcJmTZYOYeri0ibCULscFMMkjdUMz7SUREh9AiCK1IzTqgYGlI0Y8nqRihWy4pXCkShNZR85EB4VeK+HeRdWgVoAR+Msx2mGAVzT9dUknQwmkiHqydpZpFZZrLMamPfwgI2orjO0OFgJouRlmuHU8TKuA25ROkf7ttqjKIHGV+vc06d3lF8eGdTLxw3nJ2f/tH+dTURlHc/9rjj02jwxk7HDZfb+pD+9o5AmyWNe/75JqG7Ab6XKHcd7OU45TVL1d8S979rHGRdzwIAAA==", "balance", "version"));
        items.Add(new Fixture("diplomacy", "H4sIAAAAAAAEAJXU0U6DMBiG4VtpegOjQKFN1h0tSzyeifHwp62jYbRLx2a4e6dxxamT32MeXj7SwLI/7Qf3bCGu3WEfetAjOdt4dMEryig5tpDzSlHJ6roEzqVgHISpwEgoRVPlmciY1vDCmc5ZKSWYWtRC28IUhZWFbUpRaw50tTyAiwQU3Q4Q+3DyhpJG0YcY/BCtpcR5NzjYK5pRsrjHNyHusPapdYPVMbx65A2Pztjo/A7Jt93YQ+zu6unVZoffUMTuGz87+0bPrf4citsx4dkRE51b8PW5mPI3P5efen9ge7Z+IAZGRfnlolF0nV0+B90Gp+0HOrZBd79wll19jvOpX6B8nvolzqc+R/ki9SucT/0a5cvUFzif+hLl+bX/fhAY/8/zrTDnu/j5W129AVeQTeZrBQAA", "multiYearDiplomacy", "version"));
        items.Add(new Fixture("economy", "H4sIAAAAAAAEAJ2STUvEMBCG/0rIXTZp0mwL2z0oHjwJCt4nX9uBNoEmFvrvTVdcpFiQnVN4mLw8L8zJYsoTmvxsYojjQmY3JYyho5wSDJgRhnccCi2ErUNJ6qGqVUeZko5p1jDetOC1ZRqMr32rOT+KWteiMV5L5Z0V7VF5YYypmlZK3YLTWlT0fLKDIQFG19G3uMCQF0oOv+mLdXGIly1+xJid6Tf01S4pue9dN7uQCdqOzpgwP5Q2YPK12McKKLGwXEsazOVRao1uMj2E3NEnmGCGUL6M8XMF7O9MtROqflLrO1LFjqq4ufJ7ZOWOrLzJ8v/YHjb3cv4CB9eGCkECAAA=", "districtEconomy", "version"));
        items.Add(new Fixture("food", "H4sIAAAAAAAEAG2PwW7DIBBEfwXtDwSIsbFk+xj13kPOC7tNUGKIACfK3xen115HTzNvpsJYUsT7KSX6YqwhXsSTcwkpzqBAEL5nkCDKFbXpWzRKg0rbUTk3OEbNrvdycEijGlD7o/PWGq2t7/wPDcSjYdtrzz0ZMp2EZSqhsgg0w3fFvKYtUqt/sA94r23s1MJmASJzCcSxlhl0I2ryt7Yvd5lHbsTHr2zryvlD4Fa3tVkfQbxCrHvagbj+nTpj3YuUNiAOy3T45/fyC2o7TLkNAQAA", "seasonalFoodHeating", "version"));
        items.Add(new Fixture("incidents", "H4sIAAAAAAAEAJVRW46EIBC8Cun/jTgqo4l4iT0BQpEho7ABNNnbL7LxAPNDVypVVD9m+BNb+AFLL/UYhKSneQhYM/Y9DOe9xTTwaQLEyPv2OaqOa9OKEWPHrV0BrpQSajICelVrP9AyR+hwIv6y8iQXvKS2sC9shjmvnYHPkm70JTgxpXOIkmohlp1+S7r45DIkfWcV93B4QyxEgyKspTrfzpvrfxaRwhF1ke8wTjuPyiGeKIKOWLPMOK9IjU/buH2SbkRMB5+OHf/hsBY6V9hc86ewnR+nFGdzr67A+zLLH4Ep3/WkAQAA", "recovery", "version"));
        items.Add(new Fixture("load-order", "H4sIAAAAAAAEAKWRUWrEMAxEr2J8gMZJnKSBOHfRSvLarNcOtpfS2zc0bfcrhdK/gRm9EdJCHq4xlepRFAfdMBrJ3JEdJmKl8FW1fQ+9nvU8aW0JGAfVzWML+qJ7rVhfRjURIXcIet59O8l1KRG24lIVdyg3I9tBCgfZSAuh8O5vgDe4cvlRwpORPjrOvkJEfsGUWYrmPPCWcqBfE5hCiu+fkeZZeE/0CCd962JTIM5ig+qMbKTAFMlXn6KRB+gYP8UcW/2f87X7H0DN9813+Xzq+gEBYbpX4QEAAA==", "snapshot", "mask"));
        items.Add(new Fixture("metabolism", "H4sIAAAAAAAEAK3Uy27DIBAF0F9B7KswYx62ZPtfeExa1BhbwarSvy9NG2WRXTK7Ga44YoHuuNDuw3rKdRH1w6Oxk/T6qIcwEPaI1MeYghvAAhhy4ei8TR05bVTfQdJtx6CUwmghoUvWOZDzGPzJl0jii841r2WSv4cXKuv+vZHIaZIXpaT4zKWNwVdq8TuVv+i6i/awSb5pKQ7zeLhdfUCAA0EOpONANAdiOBB7Q+pGMfv2QfZnKcdH9XzUwEaB4qOAj0I+quOjNB9lXqDiumxUqt9bO12j/8Zq070R5x92vwebHgUAAA==", "balance", "version"));
        items.Add(new Fixture("orders", "H4sIAAAAAAAEAL3XwY6bMBAG4FdBfoGFNNCNtKy0iTYhVdNKJVKOq8EMBMV4qDFL8/YlNBSiVj11ckJGwCfbv+3hadUo2xhQX02K5lW/o6IKnfoIMz8IRRZI+VEmvpvOwE/BnT+6Qdfwgg8y87NEJp7EBOZykSyCuSel66Wely6yJFhg8pil4vnpFpCkqTw772jqgnQovO6JrcXSSTELxfZL9HbA6i22YEpqdBpBWaIRTgI1hmLmusIxWIMaGjlR2hZKhcL3hSOprEDaUFjToHC+N6AKex6aD/+UXuWRNo1mol6qCfXSXbj6dAPtQFuFTNKme3mk9pAotHehYlBc0CURW0PaGsS4QuBM3uAsFbU5a/AGaUXANXBTJuo+xBmE3xME1T2YdaPzpmYMwppMjjtoFLcRH8nyJq1nuLe363jVJ87Z75FLBNiRFRooC8k4+YdjYVEaajX3njZKS2oZIzA6EaryLhDj5tlnYZT2+MMWvMf2iO2QrVuXQOyLrugrdB6BqYhtMU2lA1g0n9hKkUsoBor5PB2YJZHlOn/6NAwQY2F14+ywTAxoroT3Zf3pXII5xS0ZrlpkwnwrMrb12hf0v5gN5blCrihMIO697sp8Rs2a6yuz7s5X3PzPovThb/+0f9y+/ks//wSrhJPqYw8AAA==", "CulturalOrderEconomy", "version"));
        items.Add(new Fixture("prosperity", "H4sIAAAAAAAEAJWS3WqEMBCFX0XyAkbjTwQVtnjRvdpS+gKjGd1ANEsSBN++aoWtrVJ6eQ75zkwOk78ZbR9opJsuprnLET0hO7SuIDSmEQOeplEQZzVrkhYCBlhnPAqjmIch41ESUs54liKDDAKgjGLK6oAL3gakzJ/h3ojGSj0UZPEr1ZT51WHvDdBjQd71BMpNxPN39lWgVrr75b9I7bC5/7RvYrIWv17764hbbdGM4ObBdqc8AVNBErrsKJUCs0VU8qF0D80cYhttZichHjgHcoBazTKkdM3fUR8GBJ4RQXJEzOsP299OMH6AvS5dQve/WRW2ONhzJj5kFHZrU39h/rdW92pu3H8ewE5sp1Z+AseWmE1+AgAA", "Prosperity", "version"));
        items.Add(new Fixture("reinforcement", "H4sIAAAAAAAEAG3QwWoDIRDG8VeRuYfo7rruQgyk9NJTQ/oExhmzgqugbsu+fS29lNDrjz/Dx5wuIXjCG/noUra0Uqzsk3LxKWoQwDxqMB4P4sCB2S3ULZOGj2rymraIwO6m0DX5WEvreYvqksnUK7VrsWpo8kgJv3wIGqQEVhbTyfEnnpVzk1QG1YA43idOs1ROCWmd6kZOHVrXO2EHM87SEKd+GjjOirBXwsH59Bosi2Ztg158qmQXYMe/+oaUQnrsT/yOeyn0rLe0m1B/9fjPW87fRBDmTSwBAAA=", "AlliedReinforcement", "version"));
        items.Add(new Fixture("relay", "H4sIAAAAAAAEAM2VTW+DMAyG/0qU+1S+C1LpZdqmSdU2rZN2DmDaCJpMJhT1348OQrOych03eO0neSG2s3qHkp0exBFK+QWk2jPHD2LqRGGaLzNIAieyw8SLQivzLd+KIhYEYeJ49jJ3IUxTN2HWMk9czwlcP0xZnnkQODldr34WfgHVSCzIEbDiUsTUpgQES0rIYqqwhjbxvi5VjUAEO0BMHyXugBKJCVesfEOoQKg+d1BlAzisoNWNZK1kWxYlO5S1yK7gXvzNdmKHOmd0cW3oGaVQCLPytC1OB4bFrCwphodz0pxMffAMkIvdnDx97rmCFGUj/tfVhouC5Bwr1Tfd4gm786sglSLT6mu374jRfTHChsAtsq/eEaj1m5wusTE5RG6xuhJG6BC4RV7Oa8QaIZPepkwQ3sar9uGu/dtpVwC/mgShYdjm+P4fjG0wl/kziTgG0s/QyXzXyDdLchLyDOjSW5OIb36+HltXxMK8K/SrvpPW3xa3ow6jBgAA", "RelayNetwork", "version"));
        items.Add(new Fixture("save-header", "H4sIAAAAAAAEAG2QwWrDMBBEfyXoXixblSyB7UMoIaG0hfoDynq1jg2O5FpuE/99FYdCKL0MO2+HOUxRwzft/HSGydYOxtD5eROwoxOUzLB4+pFKlmbiUapcG2jQUsv/erZxdJlr+vwihzGvIjn7abAv3kYb+suDg7n3LsTKDjKpSoZGC543JrMoUQrONWamlUIrBYJkrtu0UVwJQmo45GmM5YpkkyJp1YqMVcUzLWHV6vC6/0A4jdAfXZFcyarx+zTgTatt72fCrkiuZiUHS37wx+UOvdklBLon736BYf4lya0v+We36gdIs17gTQEAAA==", "SaveForwardSnapshot", "schema"));
        items.Add(new Fixture("sidebar", "H4sIAAAAAAAEAGVPWwrCMBC8SsgF2qQ1GmgLojdQ8HuTTHWxVEii0tsb/RLdn9nX7M50iQMcxe2EmJN4ICa+zb1UUqQL6ZXppWm99aPR0E0Nv3EwzozeWF8T6VoHpZ1vN6NWIFgDYNXYkreW4FyjlBy6lClDZPbXXuq1qUuULr1/iivPoZc7zsuBcYYU1c/kPuV7pGmPiYu85W/hGEF52fOjOJlDucthOF04w8fbc+6qUnbVh1Dwo+SN37aHF6yQOIwGAQAA", "state", "tick"));
        items.Add(new Fixture("trade", "H4sIAAAAAAAEAIXRMWvDMBAF4L8itJdEtiQ3EAVKodCliw2dT7qzI2xLcFYS+u9rSJe2Ab/x3jccvGPHgPQKDFdIbTgTXiYSV+Il5uSkkmKCpfz0XQyjk1Vj92vuzUvE+/VppRgHWoqTdOixqi1po7U2qjGgnpEM+IbA+lB5SxWGXvdKQQ01ovdeEXlz0L6xhPJ0/ICyPiASzORkW4DnfEkoxZAz3uI0OWmMFLs/8J1zKky05d4yD5vo8xwLBc63tCW7iMQxDb/c/r9rx68ZeHzAdo9mOH0D1gT0o50BAAA=", "TradeCaravanSchedule", "version"));
        items.Add(new Fixture("workshop", "H4sIAAAAAAAEAN2Uy46bMBSGXyViO1KHmNgBCZCmbbA0mokIIWHMzjfCxQEEDJA8fR2NUqmz6KJdtQvr6Fz0/Tq/bLtT01V93rSvcqCCDnRxLmrPWBqLM509wzKNRZ9TAJFnIMZtbpmAIdtG0EKZhUyHrzNbMMFtB3C04mK9lpIxh8IM8TUVCDCTIwkBz7jhuy3lFT3JRSE8o6hz2RUDrbn8whvV1Bc9QFnzPvjhZjmmm6USONiQtygPy3kiybYjiVD7ZPdAE9ikb8+t7r8TcNDH6RmAMPzm/DKn8y0D0TbVjAgHJolXnvv4oeFmjRKy6/0QzyNJIszAXGnoVYuB1/3K0rGn8WrUkFu0Xywyv5T8BtViQRWdnT7Fxwu/3qB3mtt2cizk5D/tPF2+Z66sT6rocz9KYM2wutKnW/tedUva0lr20t+fA70CVBwcdP9nWZM+rPudh538GwcvaTyNHAclBUGdHlQVltMYJ04VJ0eTHKJc4M3Df+uefgZK/LF9QtvH8E5v+TUnYMhTcHxOv+utzU+ck/fvX8DHz1+G/wMoqKgNRQQAAA==", "workshopMetadata", "min"));
        return items;
    }

    private static string Inflate(string value)
    {
        using (MemoryStream input = new MemoryStream(Convert.FromBase64String(value)))
        using (GZipStream gzip = new GZipStream(input, CompressionMode.Decompress))
        using (StreamReader reader = new StreamReader(gzip, Encoding.UTF8)) return reader.ReadToEnd();
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
        return doc;
    }
    private static string Hash(string text, bool uppercase)
    {
        using (SHA256 sha = SHA256.Create())
        {
            string hex = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
            return uppercase ? hex : hex.ToLowerInvariant();
        }
    }
    // Independently determine the payload convention from the original digest before mutations.
    private static int HashMode(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        string attribute = root.HasAttribute("sha256") ? "sha256" : "digest";
        string expected = root.GetAttribute(attribute);
        string[] payloads = Payloads(doc, attribute);
        for (int i = 0; i < payloads.Length; i++)
            if (String.Equals(Hash(payloads[i], false), expected, StringComparison.OrdinalIgnoreCase)) return i;
        throw new InvalidOperationException("Unknown digest convention for " + root.Name);
    }
    private static string[] Payloads(XmlDocument doc, string attribute)
    {
        XmlDocument copy = Parse(doc.OuterXml); copy.DocumentElement.RemoveAttribute(attribute);
        XmlNode first = doc.DocumentElement.FirstChild;
        return new string[] { copy.OuterXml, doc.DocumentElement.InnerXml, first == null ? "" : first.OuterXml };
    }
    private static string Rehash(XmlDocument doc, int mode)
    {
        XmlElement root = doc.DocumentElement;
        string attribute = root.HasAttribute("sha256") ? "sha256" : "digest";
        bool uppercase = root.GetAttribute(attribute).ToUpperInvariant() == root.GetAttribute(attribute);
        root.SetAttribute(attribute, Hash(Payloads(doc, attribute)[mode], uppercase));
        return doc.OuterXml;
    }
    private static void Read(string name, string xml)
    {
        switch (name)
        {
            case "arsenal": CulturalArsenalTacticalProfileModel.FromXml(xml); break;
            case "atlas": ArtAtlasSnapshotXml.Deserialize(xml); break;
            case "backstory": BackstoryCompatibilityXml.Deserialize(xml); break;
            case "chronicle": OpeningLetterAndMilestoneDirectorModel.FromXml(xml); break;
            case "council": SixNationTreatyAndCouncilBalanceModel.FromXml(xml); break;
            case "diplomacy": MultiYearDiplomacyStabilityModel.Deserialize(xml); break;
            case "economy": DistrictEconomyFlowXml.Deserialize(xml); break;
            case "food": SeasonalFoodAndHeatingXmlCodec.Deserialize(xml); break;
            case "incidents": DelegatedIncidentRecoveryModel.FromXml(xml); break;
            case "load-order": ModLoadOrderDiagnosticsModel.FromXml(xml); break;
            case "metabolism": XenotypeMetabolismBalanceModel.FromXml(xml); break;
            case "orders": CulturalOrderEconomyModel.FromXml(xml); break;
            case "prosperity": ProsperityVictoryArcXml.Deserialize(xml); break;
            case "reinforcement": AlliedReinforcementScoreModel.FromXml(xml); break;
            case "relay": OdysseyOrbitalRelayNetworkXml.Deserialize(xml); break;
            case "save-header": SaveMigrationForwardCompatModel.Deserialize(xml); break;
            case "sidebar": LiveSidebarAlertModel.FromXml(xml); break;
            case "trade": TradeCaravanScheduleModel.FromXml(xml); break;
            case "workshop": WorkshopMetadataXml.Read(xml); break;
            default: throw new InvalidOperationException("Unknown model " + name);
        }
    }
    private static void Check(bool ok, string label)
    {
        if (ok) passed++; else { failed++; Console.Error.WriteLine("FAIL " + label); }
    }
    private static void Reject(string name, string xml, string label)
    {
        try { Read(name, xml); Check(false, name + " " + label + " accepted"); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (InvalidOperationException) { Check(true, label); }
        catch (XmlException) { Check(true, label); }
        catch (OverflowException) { Check(true, label); }
        catch (InvalidDataException) { Check(true, label); }
    }
    private static void TestModel(Fixture item, Random random)
    {
        string xml = Inflate(item.Encoded);
        Read(item.Name, xml); Check(true, item.Name + " valid baseline");
        XmlDocument baseline = Parse(xml); int mode = HashMode(baseline);
        Check(Rehash(Parse(xml), mode) == xml, item.Name + " independent digest");
        string root = baseline.DocumentElement.Name;
        Reject(item.Name, "<!DOCTYPE " + root + " [<!ENTITY e 'text'>]>" + xml, "internal DTD");
        Reject(item.Name, "<!DOCTYPE " + root + " [<!ENTITY e SYSTEM 'file:///nonexistent-inheritance-xxe'>]>" + xml, "external entity DTD");
        Reject(item.Name, "<!DOCTYPE " + root + " SYSTEM 'file:///nonexistent-inheritance-dtd'>" + xml, "external DTD");
        int quote = xml.IndexOf('"');
        int endQuote = xml.IndexOf('"', quote + 1);
        string entityXml = xml.Substring(0, quote + 1) + "&e;" + xml.Substring(endQuote);
        Reject(item.Name, "<!DOCTYPE " + root + " [<!ENTITY e SYSTEM 'file:///nonexistent-inheritance-xxe'>]>" + entityXml, "external entity reference");
        Reject(item.Name, xml.Substring(0, xml.Length - 1), "truncated XML");
        XmlDocument doc = Parse(xml); doc.DocumentElement.SetAttribute("unexpected", "x");
        Reject(item.Name, doc.OuterXml, "unexpected root attribute");
        doc = Parse(xml); string hashName = doc.DocumentElement.HasAttribute("sha256") ? "sha256" : "digest";
        doc.DocumentElement.SetAttribute(hashName, new string('0', 64));
        Reject(item.Name, doc.OuterXml, "digest tampering");
        string[] values = { "-" + random.Next(2, 100000).ToString(CultureInfo.InvariantCulture), "2147483648", "999999999999999999999999999999999999", "not-a-number", "" };
        int start = random.Next(values.Length);
        for (int i = 0; i < values.Length; i++)
        {
            string value = values[(start + i) % values.Length];
            doc = Parse(xml); XmlNodeList nodes = doc.GetElementsByTagName(item.Tag);
            if (nodes.Count == 0) throw new InvalidOperationException("Missing mutation target " + item.Name);
            XmlElement target = (XmlElement)nodes[0];
            if (!target.HasAttribute(item.Attribute)) throw new InvalidOperationException("Missing mutation attribute " + item.Name);
            target.SetAttribute(item.Attribute, value);
            Reject(item.Name, Rehash(doc, mode), "rehashed " + item.Tag + "/@" + item.Attribute + "=" + value);
        }
        Console.WriteLine(item.Name + ": 14 checks");
    }
    private static void RehashedExcludedDlc(Fixture item, string tag, string attribute)
    {
        string xml = Inflate(item.Encoded);
        XmlDocument doc = Parse(xml);
        int mode = HashMode(doc);
        XmlNodeList nodes = doc.GetElementsByTagName(tag);
        if (nodes.Count == 0) throw new InvalidOperationException("Missing DLC field in " + item.Name);
        XmlElement target = (XmlElement)nodes[0];
        if (attribute == null) target.InnerText = Excluded;
        else
        {
            if (!target.HasAttribute(attribute)) throw new InvalidOperationException("Missing DLC attribute in " + item.Name);
            target.SetAttribute(attribute, Excluded);
        }
        Reject(item.Name, Rehash(doc, mode), "rehashed excluded DLC field");
    }
    private static void DlcCases()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(Dlcs[i]);
            OpeningChronicleCatalogue.ValidateDlcs(selected.ToArray());
            DistrictEconomyFlowModel state = new DistrictEconomyFlowModel(100, selected.ToArray(), new DistrictEconomyEvent[0]);
            string xml = DistrictEconomyFlowXml.Serialize(state);
            DistrictEconomyFlowXml.Deserialize(xml);
            Check(true, "DLC mask " + mask.ToString(CultureInfo.InvariantCulture));
        }
        try { OpeningChronicleCatalogue.ValidateDlcs(new string[] { Excluded }); Check(false, "excluded DLC accepted"); }
        catch (ArgumentException) { Check(true, "excluded DLC rejected"); }
        try { new DistrictEconomyFlowModel(100, new string[] { Excluded }, new DistrictEconomyEvent[0]); Check(false, "excluded economy DLC accepted"); }
        catch (ArgumentException) { Check(true, "excluded economy DLC rejected"); }
    }
    private static void ValidRehashedEdit(List<Fixture> fixtures)
    {
        foreach (Fixture fixture in fixtures)
        {
            if (fixture.Name != "economy") continue;
            XmlDocument doc = Parse(Inflate(fixture.Encoded));
            int mode = HashMode(doc);
            doc.DocumentElement.SetAttribute("initialSilver", "100001");
            string edited = Rehash(doc, mode);
            DistrictEconomyFlowModel value = DistrictEconomyFlowXml.Deserialize(edited);
            Check(DistrictEconomyFlowXml.Serialize(value) == edited, "valid rehashed edit is accepted");
            return;
        }
        throw new InvalidOperationException("Missing economy fixture");
    }
    public static int Main()
    {
        try
        {
            List<Fixture> fixtures = Fixtures();
            Check(fixtures.Count == 19, "19 models");
            Random random = new Random(Seed);
            foreach (Fixture fixture in fixtures) TestModel(fixture, random);
            foreach (Fixture fixture in fixtures)
            {
                if (fixture.Name == "arsenal" || fixture.Name == "economy") RehashedExcludedDlc(fixture, "dlc", "name");
                if (fixture.Name == "reinforcement") RehashedExcludedDlc(fixture, "Dlc", "name");
                if (fixture.Name == "prosperity") RehashedExcludedDlc(fixture, "Item", "name");
                if (fixture.Name == "save-header") RehashedExcludedDlc(fixture, "Dlc", null);
            }
            DlcCases();
            ValidRehashedEdit(fixtures);
        }
        catch (Exception ex) { failed++; Console.Error.WriteLine("UNEXPECTED " + ex); }
        Console.WriteLine("Seed=" + Seed + " passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
