using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum WorkforceRole { Farming, Mining, Crafting, Social, Medical }

    // Percentages are caller-supplied observations, not native game values.
    public sealed class WorkforceResident
    {
        private readonly int[] skills;
        public string Id { get; private set; }
        public int Fatigue { get; private set; }
        public int Morale { get; private set; }
        public int Injury { get; private set; }
        public bool Available { get { return Fatigue < 80 && Morale > 20 && Injury < 50; } }

        public WorkforceResident(string id, int fatigue, int morale, int injury, int[] skills)
        {
            DelegatedWorkforceAllocationModel.ValidateId(id);
            if (fatigue < 0 || fatigue > 100) throw new ArgumentOutOfRangeException("fatigue");
            if (morale < 0 || morale > 100) throw new ArgumentOutOfRangeException("morale");
            if (injury < 0 || injury > 100) throw new ArgumentOutOfRangeException("injury");
            if (skills == null) throw new ArgumentNullException("skills");
            if (skills.Length != 5) throw new ArgumentException("Exactly five skills are required.", "skills");
            this.skills = (int[])skills.Clone();
            foreach (int skill in this.skills) if (skill < 0 || skill > 20) throw new ArgumentOutOfRangeException("skills");
            Id = id; Fatigue = fatigue; Morale = morale; Injury = injury;
        }
        public int Skill(WorkforceRole role) { return skills[DelegatedWorkforceAllocationModel.RoleIndex(role)]; }
        public WorkforceResident WithCondition(int fatigue, int morale, int injury)
        { return new WorkforceResident(Id, fatigue, morale, injury, skills); }
    }

    public sealed class WorkforceAssignment
    {
        public string ResidentId { get; private set; }
        public WorkforceRole Role { get; private set; }
        public long Suitability { get; private set; }
        internal WorkforceAssignment(string id, WorkforceRole role, long suitability)
        { ResidentId = id; Role = role; Suitability = suitability; }
    }

    // One site and one planning interval. Maximize filled slots, then total suitability.
    // Thresholds and scoring are explicit provisional policy, not game mechanics.
    // Replacing a resident's condition and constructing a new snapshot replans globally.
    public sealed class DelegatedWorkforceAllocationModel
    {
        private const int Limit = 128;
        private readonly int[] demand;
        private readonly ReadOnlyCollection<WorkforceResident> residents;
        private readonly ReadOnlyCollection<WorkforceAssignment> assignments;
        public string SiteId { get; private set; }
        public ReadOnlyCollection<WorkforceResident> Residents { get { return residents; } }
        public ReadOnlyCollection<WorkforceAssignment> Assignments { get { return assignments; } }
        public int Demand(WorkforceRole role) { return demand[RoleIndex(role)]; }

        internal static int RoleIndex(WorkforceRole role)
        { int value = (int)role; if (value < 0 || value >= 5) throw new ArgumentOutOfRangeException("role"); return value; }
        internal static void ValidateId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (String.IsNullOrWhiteSpace(id) || id.Length > 128 || id != id.Trim()) throw new ArgumentException("Invalid identifier.", "id");
            if (id.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0 || ContainsExcluded(id)) throw new ArgumentException("Invalid identifier.", "id");
            XmlConvert.VerifyXmlChars(id);
        }
        private static bool ContainsExcluded(string value)
        { return value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0; }

        public DelegatedWorkforceAllocationModel(string siteId, int[] demand, IEnumerable<WorkforceResident> residents)
        {
            ValidateId(siteId);
            if (demand == null) throw new ArgumentNullException("demand");
            if (demand.Length != 5) throw new ArgumentException("Exactly five demands are required.", "demand");
            this.demand = (int[])demand.Clone();
            foreach (int count in this.demand) if (count < 0 || count > Limit) throw new ArgumentOutOfRangeException("demand");
            if (residents == null) throw new ArgumentNullException("residents");
            SortedDictionary<string, WorkforceResident> ordered = new SortedDictionary<string, WorkforceResident>(StringComparer.Ordinal);
            foreach (WorkforceResident resident in residents)
            {
                if (resident == null) throw new ArgumentException("Null resident.", "residents");
                if (ordered.ContainsKey(resident.Id)) throw new ArgumentException("Duplicate resident identifier.", "residents");
                ordered.Add(resident.Id, resident);
                if (ordered.Count > Limit) throw new ArgumentException("Too many residents.", "residents");
            }
            if (ordered.Count == 0) throw new ArgumentException("At least one resident is required.", "residents");
            SiteId = siteId;
            this.residents = new List<WorkforceResident>(ordered.Values).AsReadOnly();
            assignments = Allocate().AsReadOnly();
        }

        public DelegatedWorkforceAllocationModel WithCondition(string residentId, int fatigue, int morale, int injury)
        {
            ValidateId(residentId);
            List<WorkforceResident> changed = new List<WorkforceResident>();
            bool found = false;
            foreach (WorkforceResident resident in residents)
            {
                if (resident.Id == residentId) { changed.Add(resident.WithCondition(fatigue, morale, injury)); found = true; }
                else changed.Add(resident);
            }
            if (!found) throw new ArgumentException("Unknown resident.", "residentId");
            return new DelegatedWorkforceAllocationModel(SiteId, demand, changed);
        }

        public static long Score(WorkforceResident resident, WorkforceRole role)
        {
            if (resident == null) throw new ArgumentNullException("resident");
            return (long)(resident.Skill(role) + 1) * (100 - resident.Fatigue) * (50 + resident.Morale) * (100 - resident.Injury);
        }

        private sealed class Edge
        {
            internal int To, Reverse, Capacity;
            internal long Cost;
            internal Edge(int to, int reverse, int capacity, long cost)
            { To = to; Reverse = reverse; Capacity = capacity; Cost = cost; }
        }
        private static void AddEdge(List<Edge>[] graph, int from, int to, int capacity, long cost)
        {
            Edge forward = new Edge(to, graph[to].Count, capacity, cost);
            Edge reverse = new Edge(from, graph[from].Count, 0, -cost);
            graph[from].Add(forward); graph[to].Add(reverse);
        }
        private List<WorkforceAssignment> Allocate()
        {
            int n = residents.Count, roleStart = n + 1, sink = roleStart + 5, size = sink + 1;
            List<Edge>[] graph = new List<Edge>[size];
            for (int i = 0; i < size; i++) graph[i] = new List<Edge>();
            for (int i = 0; i < n; i++)
            {
                if (!residents[i].Available) continue;
                AddEdge(graph, 0, i + 1, 1, 0);
                for (int role = 0; role < 5; role++) AddEdge(graph, i + 1, roleStart + role, 1, -Score(residents[i], (WorkforceRole)role));
            }
            for (int role = 0; role < 5; role++) AddEdge(graph, roleStart + role, sink, demand[role], 0);
            // Shortest residual augmenting paths allow earlier choices to be reassigned.
            while (true)
            {
                long[] distance = new long[size]; int[] previousNode = new int[size]; int[] previousEdge = new int[size];
                for (int i = 0; i < size; i++) { distance[i] = Int64.MaxValue; previousNode[i] = -1; }
                distance[0] = 0;
                for (int pass = 0; pass < size - 1; pass++)
                {
                    bool changed = false;
                    for (int u = 0; u < size; u++)
                    {
                        if (distance[u] == Int64.MaxValue) continue;
                        for (int j = 0; j < graph[u].Count; j++)
                        {
                            Edge edge = graph[u][j];
                            if (edge.Capacity > 0 && distance[u] + edge.Cost < distance[edge.To])
                            { distance[edge.To] = distance[u] + edge.Cost; previousNode[edge.To] = u; previousEdge[edge.To] = j; changed = true; }
                        }
                    }
                    if (!changed) break;
                }
                if (previousNode[sink] < 0) break;
                for (int v = sink; v != 0; v = previousNode[v])
                {
                    Edge edge = graph[previousNode[v]][previousEdge[v]];
                    edge.Capacity--; graph[v][edge.Reverse].Capacity++;
                }
            }
            List<WorkforceAssignment> result = new List<WorkforceAssignment>();
            for (int i = 0; i < n; i++)
                foreach (Edge edge in graph[i + 1])
                    if (edge.To >= roleStart && edge.To < sink && edge.Capacity == 0)
                    { WorkforceRole role = (WorkforceRole)(edge.To - roleStart); result.Add(new WorkforceAssignment(residents[i].Id, role, Score(residents[i], role))); }
            return result;
        }

        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string WriteXml(string digest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("workforce"); writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteAttributeString("site", SiteId);
                writer.WriteStartElement("demand");
                for (int i = 0; i < 5; i++) writer.WriteAttributeString(((WorkforceRole)i).ToString(), Number(demand[i]));
                writer.WriteEndElement();
                foreach (WorkforceResident resident in residents)
                {
                    writer.WriteStartElement("resident"); writer.WriteAttributeString("id", resident.Id);
                    writer.WriteAttributeString("fatigue", Number(resident.Fatigue)); writer.WriteAttributeString("morale", Number(resident.Morale)); writer.WriteAttributeString("injury", Number(resident.Injury));
                    for (int i = 0; i < 5; i++) writer.WriteAttributeString(((WorkforceRole)i).ToString(), Number(resident.Skill((WorkforceRole)i)));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }
        public string Digest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(WriteXml(null));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder result = new StringBuilder(64);
                foreach (byte value in hash) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml() { return WriteXml(Digest()); }

        private static int ReadNumber(XmlElement element, string attribute)
        {
            int result;
            if (!Int32.TryParse(element.GetAttribute(attribute), NumberStyles.None, CultureInfo.InvariantCulture, out result)) throw new FormatException("Invalid number: " + attribute);
            return result;
        }
        public static DelegatedWorkforceAllocationModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml) || xml.Length > 200000 || ContainsExcluded(xml)) throw new ArgumentException("Invalid XML input.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 200000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "workforce" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root or version.");
            XmlElement demandElement = root.FirstChild as XmlElement;
            if (demandElement == null || demandElement.Name != "demand") throw new FormatException("Missing demand.");
            int[] demand = new int[5];
            for (int i = 0; i < 5; i++) demand[i] = ReadNumber(demandElement, ((WorkforceRole)i).ToString());
            List<WorkforceResident> residents = new List<WorkforceResident>();
            for (XmlNode node = demandElement.NextSibling; node != null; node = node.NextSibling)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "resident") throw new FormatException("Unexpected node.");
                int[] skills = new int[5];
                for (int i = 0; i < 5; i++) skills[i] = ReadNumber(element, ((WorkforceRole)i).ToString());
                residents.Add(new WorkforceResident(element.GetAttribute("id"), ReadNumber(element, "fatigue"), ReadNumber(element, "morale"), ReadNumber(element, "injury"), skills));
                if (residents.Count > Limit) throw new FormatException("Too many residents.");
            }
            DelegatedWorkforceAllocationModel result = new DelegatedWorkforceAllocationModel(root.GetAttribute("site"), demand, residents);
            // Require exactly the canonical representation, which rejects unknown nodes,
            // attributes, duplicate fields, alternative encodings and tampered digests.
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
