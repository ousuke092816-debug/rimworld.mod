using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;

public static class IdempotentOperationIdAndReplayGuardModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " (no exception)"); }
        catch (Exception ex) { Check(ex.GetType() == typeof(T), name + " (" + ex.GetType().Name + ")"); }
    }
    private static GuardedOperation Op(long id, string dlc, OperationReceipt receipt)
    { return new GuardedOperation(id, dlc, receipt); }
    private static void BadXml<T>(string xml, string name) where T : Exception
    { Throws<T>(delegate { IdempotentOperationIdAndReplayGuardModel.FromXml(xml); }, name); }
    public static int Main()
    {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string dlc in dlcs)
        {
            GuardedOperation a = Op(1, dlc, OperationReceipt.Accepted);
            GuardedOperation u = Op(2, dlc, OperationReceipt.Unknown);
            Check(a.Id == 1 && a.Dlc == dlc && a.Receipt == OperationReceipt.Accepted, dlc + " accepted");
            Check(u.Id == 2 && u.Dlc == dlc && u.Receipt == OperationReceipt.Unknown, dlc + " unknown");
        }
        Throws<ArgumentOutOfRangeException>(delegate { Op(0, "Royalty", OperationReceipt.Accepted); }, "zero id");
        Throws<ArgumentOutOfRangeException>(delegate { Op(-1, "Royalty", OperationReceipt.Accepted); }, "negative id");
        Throws<ArgumentNullException>(delegate { Op(1, null, OperationReceipt.Accepted); }, "null dlc");
        Throws<ArgumentException>(delegate { Op(1, "Anomaly", OperationReceipt.Accepted); }, "excluded dlc");
        Throws<ArgumentException>(delegate { Op(1, "royalty", OperationReceipt.Accepted); }, "dlc case");
        Throws<ArgumentException>(delegate { Op(1, "", OperationReceipt.Accepted); }, "empty dlc");
        Throws<ArgumentOutOfRangeException>(delegate { Op(1, "Royalty", (OperationReceipt)42); }, "invalid receipt");
        Throws<ArgumentOutOfRangeException>(delegate { new IdempotentOperationIdAndReplayGuardModel(-1, new GuardedOperation[0]); }, "negative last");
        Throws<ArgumentNullException>(delegate { new IdempotentOperationIdAndReplayGuardModel(0, null); }, "null history");
        Throws<ArgumentException>(delegate { new IdempotentOperationIdAndReplayGuardModel(1, new GuardedOperation[] { null }); }, "null item");
        GuardedOperation one = Op(1, "Royalty", OperationReceipt.Accepted);
        GuardedOperation two = Op(2, "Biotech", OperationReceipt.Unknown);
        Throws<ArgumentException>(delegate { new IdempotentOperationIdAndReplayGuardModel(1, new GuardedOperation[] { two }); }, "history above last");
        Throws<ArgumentException>(delegate { new IdempotentOperationIdAndReplayGuardModel(2, new GuardedOperation[] { one, one }); }, "duplicate history");
        Throws<ArgumentException>(delegate { new IdempotentOperationIdAndReplayGuardModel(2, new GuardedOperation[] { two, one }); }, "descending history");
        List<GuardedOperation> source = new List<GuardedOperation>(); source.Add(one);
        IdempotentOperationIdAndReplayGuardModel copy = new IdempotentOperationIdAndReplayGuardModel(2, source);
        source.Clear();
        Check(copy.Operations.Count == 1 && copy.LastIssuedId == 2, "defensive history copy and gap");
        Throws<NotSupportedException>(delegate { copy.Operations.Add(two); }, "read only history");
        IdempotentOperationIdAndReplayGuardModel empty = IdempotentOperationIdAndReplayGuardModel.Empty();
        Check(empty.LastIssuedId == 0 && empty.Operations.Count == 0 && empty.AutomaticRetryCount == 0, "empty state");
        IdempotentOperationIdAndReplayGuardModel first = empty.RecordNext("Royalty", OperationReceipt.Accepted);
        IdempotentOperationIdAndReplayGuardModel second = first.Record(two);
        Check(first.LastIssuedId == 1 && first.Operations.Count == 1, "first issued");
        Check(second.LastIssuedId == 2 && second.Operations.Count == 2 && second.Operations[1].Receipt == OperationReceipt.Unknown, "second recorded");
        Check(empty.Operations.Count == 0 && first.Operations.Count == 1, "persistent snapshots");
        Throws<ArgumentNullException>(delegate { first.Record(null); }, "null record");
        Throws<InvalidOperationException>(delegate { first.Record(one); }, "replay rejected");
        Throws<InvalidOperationException>(delegate { empty.Record(two); }, "skip rejected");
        Throws<ArgumentException>(delegate { first.RecordNext("invalid", OperationReceipt.Unknown); }, "record next invalid dlc");
        Check(Object.ReferenceEquals(second, second.NotificationFailed(1)), "notification first unchanged");
        Check(Object.ReferenceEquals(second, second.NotificationFailed(2)), "notification unknown receipt unchanged");
        Check(second.AutomaticRetryCount == 0 && second.LastIssuedId == 2, "no automatic retry");
        Throws<ArgumentOutOfRangeException>(delegate { second.NotificationFailed(0); }, "notification zero");
        Throws<ArgumentOutOfRangeException>(delegate { second.NotificationFailed(-1); }, "notification negative");
        Throws<ArgumentException>(delegate { second.NotificationFailed(3); }, "notification missing");
        IdempotentOperationIdAndReplayGuardModel max = new IdempotentOperationIdAndReplayGuardModel(Int64.MaxValue, new GuardedOperation[0]);
        Throws<InvalidOperationException>(delegate { max.RecordNext("Royalty", OperationReceipt.Accepted); }, "exhausted next");
        Throws<InvalidOperationException>(delegate { max.Record(one); }, "exhausted record");
        Check(empty.ToXml() == "<operationGuard lastIssuedId=\"0\" />", "empty xml");
        string xml = second.ToXml();
        Check(xml == "<operationGuard lastIssuedId=\"2\"><operation id=\"1\" dlc=\"Royalty\" receipt=\"Accepted\" /><operation id=\"2\" dlc=\"Biotech\" receipt=\"Unknown\" /></operationGuard>", "canonical xml");
        IdempotentOperationIdAndReplayGuardModel round = IdempotentOperationIdAndReplayGuardModel.FromXml(xml);
        Check(round.ToXml() == xml, "xml roundtrip");
        Check(round.LastIssuedId == 2 && round.Operations.Count == 2, "roundtrip fields");
        Check(round.Operations[0].Dlc == "Royalty" && round.Operations[1].Receipt == OperationReceipt.Unknown, "roundtrip operation fields");
        Check(round.Digest() == second.Digest() && second.Digest().Length == 64, "stable digest");
        Check(empty.Digest() != second.Digest(), "digest changes");
        Check(IdempotentOperationIdAndReplayGuardModel.FromXml("<operationGuard lastIssuedId=\"5\"> \n </operationGuard>").LastIssuedId == 5, "whitespace and gap");
        Check(IdempotentOperationIdAndReplayGuardModel.FromXml(max.ToXml()).LastIssuedId == Int64.MaxValue, "max roundtrip");
        Throws<ArgumentNullException>(delegate { IdempotentOperationIdAndReplayGuardModel.FromXml(null); }, "null xml");
        BadXml<XmlException>("<!DOCTYPE operationGuard [<!ENTITY x 'x'>]><operationGuard lastIssuedId='0'/>", "dtd prohibited");
        BadXml<XmlException>("<operationGuard", "malformed xml");
        BadXml<FormatException>("<wrong lastIssuedId='0'/>", "wrong root");
        BadXml<FormatException>("<operationGuard xmlns='urn:x' lastIssuedId='0'/>", "root namespace");
        BadXml<FormatException>("<operationGuard/>", "missing last");
        BadXml<FormatException>("<operationGuard lastIssuedId='0' extra='x'/>", "extra root attribute");
        foreach (string id in new string[] { "", "-1", "+1", "01", " 1", "1 ", "9223372036854775808" })
            BadXml<FormatException>("<operationGuard lastIssuedId='" + id + "'/>", "invalid last " + id);
        BadXml<FormatException>("<operationGuard lastIssuedId='1'><other/></operationGuard>", "unknown element");
        BadXml<FormatException>("<operationGuard lastIssuedId='1'><!--comment--></operationGuard>", "comment");
        BadXml<FormatException>("<operationGuard lastIssuedId='1'>text</operationGuard>", "text");
        BadXml<FormatException>("<operationGuard lastIssuedId='1'><operation id='1' dlc='Royalty'/></operationGuard>", "missing receipt");
        BadXml<FormatException>("<operationGuard lastIssuedId='1'><operation id='1' dlc='Royalty' receipt='Accepted' x='1'/></operationGuard>", "extra item attribute");
        BadXml<FormatException>("<operationGuard lastIssuedId='1'><operation id='1' dlc='Royalty' receipt='accepted'/></operationGuard>", "receipt case");
        BadXml<FormatException>("<operationGuard lastIssuedId='1'><operation id='1' dlc='Royalty' receipt='Accepted'>text</operation></operationGuard>", "item child");
        foreach (string id in new string[] { "0", "01", "-1", "+1", "9223372036854775808" })
            BadXml<FormatException>("<operationGuard lastIssuedId='1'><operation id='" + id + "' dlc='Royalty' receipt='Accepted'/></operationGuard>", "invalid item id " + id);
        BadXml<ArgumentException>("<operationGuard lastIssuedId='1'><operation id='1' dlc='unknown' receipt='Accepted'/></operationGuard>", "unsupported xml dlc");
        BadXml<ArgumentException>("<operationGuard lastIssuedId='0'><operation id='1' dlc='Royalty' receipt='Accepted'/></operationGuard>", "xml item above last");
        BadXml<ArgumentException>("<operationGuard lastIssuedId='1'><operation id='1' dlc='Royalty' receipt='Accepted'/><operation id='1' dlc='Royalty' receipt='Unknown'/></operationGuard>", "xml duplicate");
        Console.WriteLine("Passed: " + passed + ", Failed: " + failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
}
