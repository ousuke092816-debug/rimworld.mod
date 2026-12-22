using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public sealed class RefugeeShelterInput
    {
        public string Id { get; private set; }
        public int Capacity { get; private set; }
        public int Occupied { get; private set; }
        public RefugeeShelterInput(string id, int capacity, int occupied)
        {
            RefugeeEvacuationFlowAndShelterModel.CheckId(id);
            if (capacity < 0 || occupied < 0 || occupied > capacity) throw new ArgumentOutOfRangeException("occupied");
            Id = id; Capacity = capacity; Occupied = occupied;
        }
    }

    public sealed class RefugeeShelterAllocation
    {
        public string Id { get; private set; }
        public int Admitted { get; private set; }
        internal RefugeeShelterAllocation(string id, int admitted) { Id = id; Admitted = admitted; }
    }

    // All rates are caller-supplied whole units per person per day. Return capacity is for the entire plan.
    public sealed class RefugeeEvacuationFlowAndShelterModel
    {
        private readonly ReadOnlyCollection<RefugeeShelterInput> shelters;
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<RefugeeShelterAllocation> allocations;
        public string OriginId { get; private set; }
        public int Displaced { get; private set; }
        public int Days { get; private set; }
        public int FoodPerPersonDay { get; private set; }
        public int SanitationPerPersonDay { get; private set; }
        public int ReturnCapacity { get; private set; }
        public bool ReturnSafe { get; private set; }
        public int Sheltered { get; private set; }
        public int Unsheltered { get { return Displaced - Sheltered; } }
        public long FoodDemand { get; private set; }
        public long SanitationDemand { get; private set; }
        public int PlannedReturn { get; private set; }
        public int RemainingAfterReturn { get { return Displaced - PlannedReturn; } }
        public ReadOnlyCollection<RefugeeShelterInput> Shelters { get { return shelters; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<RefugeeShelterAllocation> Allocations { get { return allocations; } }

        internal static void CheckId(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Trim() != value) throw new ArgumentException("Invalid identifier.");
            for (int i = 0; i < value.Length; i++)
                if (!(value[i] >= 'a' && value[i] <= 'z') && !(value[i] >= 'A' && value[i] <= 'Z') && !(value[i] >= '0' && value[i] <= '9') && value[i] != '_' && value[i] != '-' && value[i] != '.') throw new ArgumentException("Invalid identifier.");
        }
        public RefugeeEvacuationFlowAndShelterModel(string originId, int displaced, int days, int foodPerPersonDay, int sanitationPerPersonDay, int returnCapacity, bool returnSafe, IEnumerable<RefugeeShelterInput> shelterInputs, IEnumerable<string> enabledDlcs)
        {
            CheckId(originId);
            if (displaced < 0 || days < 1 || foodPerPersonDay < 0 || sanitationPerPersonDay < 0 || returnCapacity < 0) throw new ArgumentOutOfRangeException("displaced");
            if (shelterInputs == null || enabledDlcs == null) throw new ArgumentNullException("collections");
            List<RefugeeShelterInput> s = new List<RefugeeShelterInput>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RefugeeShelterInput item in shelterInputs) {
                if (item == null) throw new ArgumentException("Null shelter.");
                if (item.Id == originId || !ids.Add(item.Id)) throw new ArgumentException("Duplicate or origin shelter.");
                s.Add(item);
            }
            s.Sort(delegate(RefugeeShelterInput a, RefugeeShelterInput b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in enabledDlcs) {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            OriginId = originId; Displaced = displaced; Days = days; FoodPerPersonDay = foodPerPersonDay; SanitationPerPersonDay = sanitationPerPersonDay; ReturnCapacity = returnCapacity; ReturnSafe = returnSafe;
            List<RefugeeShelterAllocation> aList = new List<RefugeeShelterAllocation>();
            int remaining = displaced;
            foreach (RefugeeShelterInput item in s) { int count = Math.Min(remaining, item.Capacity - item.Occupied); remaining -= count; aList.Add(new RefugeeShelterAllocation(item.Id, count)); }
            Sheltered = displaced - remaining;
            checked { FoodDemand = (long)displaced * days * foodPerPersonDay; SanitationDemand = (long)displaced * days * sanitationPerPersonDay; }
            PlannedReturn = returnSafe ? Math.Min(displaced, returnCapacity) : 0;
            shelters = s.AsReadOnly(); dlcs = d.AsReadOnly(); allocations = aList.AsReadOnly();
        }
        private static string N(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None })) {
                w.WriteStartElement("evacuation");
                w.WriteAttributeString("origin", OriginId); w.WriteAttributeString("displaced", N(Displaced)); w.WriteAttributeString("days", N(Days));
                w.WriteAttributeString("food", N(FoodPerPersonDay)); w.WriteAttributeString("sanitation", N(SanitationPerPersonDay)); w.WriteAttributeString("returnCapacity", N(ReturnCapacity)); w.WriteAttributeString("returnSafe", ReturnSafe ? "true" : "false");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); }
                foreach (RefugeeShelterInput s in shelters) { w.WriteStartElement("shelter"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("capacity", N(s.Capacity)); w.WriteAttributeString("occupied", N(s.Occupied)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static int Number(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        public static RefugeeEvacuationFlowAndShelterModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("Empty XML.");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (StringReader sr = new StringReader(xml)) using (XmlReader r = XmlReader.Create(sr, settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement e = (XmlElement)root.FirstChild;
            if (e.Name != "evacuation") throw new FormatException("Invalid payload.");
            List<string> ds = new List<string>(); List<RefugeeShelterInput> ss = new List<RefugeeShelterInput>();
            foreach (XmlNode node in e.ChildNodes) {
                XmlElement child = node as XmlElement;
                if (child == null) throw new FormatException("Invalid entry.");
                if (child.Name == "dlc") ds.Add(child.GetAttribute("id"));
                else if (child.Name == "shelter") ss.Add(new RefugeeShelterInput(child.GetAttribute("id"), Number(child, "capacity"), Number(child, "occupied")));
                else throw new FormatException("Unknown entry.");
            }
            string safe = e.GetAttribute("returnSafe"); if (safe != "true" && safe != "false") throw new FormatException("Invalid return safety.");
            RefugeeEvacuationFlowAndShelterModel result = new RefugeeEvacuationFlowAndShelterModel(e.GetAttribute("origin"), Number(e, "displaced"), Number(e, "days"), Number(e, "food"), Number(e, "sanitation"), Number(e, "returnCapacity"), safe == "true", ss, ds);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return result;
        }
    }
}
