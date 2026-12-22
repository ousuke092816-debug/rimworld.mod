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
    // Standalone planning assumptions: 15 days per season, one festival per culture,
    // +2 goodwill per attending guest, and +10% demand per attending guest.
    // These values do not implement native events or save compatibility.
    public sealed class CulturalFestivalRequest
    {
        private readonly ReadOnlyCollection<string> guests;
        public int Year { get; private set; }
        public int Season { get; private set; }
        public string Culture { get; private set; }
        public int PreferredDay { get; private set; }
        public int BaseDemand { get; private set; }
        public ReadOnlyCollection<string> Guests { get { return guests; } }

        public CulturalFestivalRequest(int year, int season, string culture, int preferredDay,
            int baseDemand, IEnumerable<string> guests)
        {
            if (year < 0 || year >= 10) throw new ArgumentOutOfRangeException("year");
            if (season < 0 || season >= 4) throw new ArgumentOutOfRangeException("season");
            CulturalFestivalCalendarModel.CultureIndex(culture);
            if (preferredDay < 0 || preferredDay >= 15) throw new ArgumentOutOfRangeException("preferredDay");
            if (baseDemand < 0 || baseDemand > 1000000) throw new ArgumentOutOfRangeException("baseDemand");
            if (guests == null) throw new ArgumentNullException("guests");
            bool[] seen = new bool[6];
            foreach (string guest in guests)
            {
                int index = CulturalFestivalCalendarModel.CultureIndex(guest);
                if (guest == culture) throw new ArgumentException("The host cannot be a guest.", "guests");
                if (seen[index]) throw new ArgumentException("Duplicate guest.", "guests");
                seen[index] = true;
            }
            List<string> ordered = new List<string>();
            for (int i = 0; i < seen.Length; i++)
                if (seen[i]) ordered.Add(CulturalFestivalCalendarModel.CultureName(i));
            Year = year; Season = season; Culture = culture; PreferredDay = preferredDay;
            BaseDemand = baseDemand; this.guests = ordered.AsReadOnly();
        }
    }

    public sealed class CulturalFestivalEvent
    {
        public CulturalFestivalRequest Request { get; private set; }
        public int Day { get; private set; }
        public int DelayDays { get; private set; }
        public int GoodwillPerGuest { get { return 2; } }
        public int ExtraDemand { get { return Request.BaseDemand * Request.Guests.Count / 10; } }
        public int TotalDemand { get { return Request.BaseDemand + ExtraDemand; } }

        internal CulturalFestivalEvent(CulturalFestivalRequest request, int day, int delayDays)
        {
            Request = request; Day = day; DelayDays = delayDays;
        }

        public int ApplyGuestGoodwill(string guest, int currentGoodwill)
        {
            CulturalFestivalCalendarModel.CultureIndex(guest);
            if (currentGoodwill < -100 || currentGoodwill > 100) throw new ArgumentOutOfRangeException("currentGoodwill");
            if (!Request.Guests.Contains(guest)) throw new ArgumentException("Culture is not attending.", "guest");
            return Math.Min(100, currentGoodwill + GoodwillPerGuest);
        }
    }

    public sealed class CulturalFestivalCalendarModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private readonly ReadOnlyCollection<CulturalFestivalEvent> events;
        public ReadOnlyCollection<CulturalFestivalEvent> Events { get { return events; } }

        internal static string CultureName(int index) { return Cultures[index]; }
        internal static int CultureIndex(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            for (int i = 0; i < Cultures.Length; i++)
                if (String.Equals(name, Cultures[i], StringComparison.Ordinal)) return i;
            throw new ArgumentException("Unknown or empty culture name.", "name");
        }

        // Requests are sorted by year, season, then canonical culture. A conflict is
        // resolved by moving forward within the same season, wrapping at its end.
        public CulturalFestivalCalendarModel(IEnumerable<CulturalFestivalRequest> requests)
        {
            if (requests == null) throw new ArgumentNullException("requests");
            CulturalFestivalRequest[,,] grid = new CulturalFestivalRequest[10, 4, 6];
            foreach (CulturalFestivalRequest request in requests)
            {
                if (request == null) throw new ArgumentException("Null festival request.", "requests");
                int c = CultureIndex(request.Culture);
                if (grid[request.Year, request.Season, c] != null) throw new ArgumentException("Duplicate festival.", "requests");
                grid[request.Year, request.Season, c] = request;
            }
            List<CulturalFestivalEvent> result = new List<CulturalFestivalEvent>(240);
            for (int year = 0; year < 10; year++)
                for (int season = 0; season < 4; season++)
                {
                    bool[] occupied = new bool[15];
                    for (int culture = 0; culture < 6; culture++)
                    {
                        CulturalFestivalRequest request = grid[year, season, culture];
                        if (request == null) throw new ArgumentException("All 240 festivals are required.", "requests");
                        int delay = 0;
                        while (occupied[(request.PreferredDay + delay) % 15]) delay++;
                        int day = (request.PreferredDay + delay) % 15;
                        occupied[day] = true;
                        result.Add(new CulturalFestivalEvent(request, day, delay));
                    }
                }
            events = result.AsReadOnly();
        }

        public static CulturalFestivalCalendarModel CreateDefault()
        {
            List<CulturalFestivalRequest> requests = new List<CulturalFestivalRequest>();
            for (int y = 0; y < 10; y++)
                for (int s = 0; s < 4; s++)
                    for (int c = 0; c < 6; c++)
                        requests.Add(new CulturalFestivalRequest(y, s, Cultures[c], (c * 2 + y + s) % 15,
                            100, new string[] { Cultures[(c + 1) % 6] }));
            return new CulturalFestivalCalendarModel(requests);
        }

        // SHA-256 covers the normalized XML without the digest attribute. It detects
        // accidental changes, but is not an authentication mechanism.
        public string Digest { get { return Hash(WriteXml(null)); } }
        public string ToXml() { return WriteXml(Digest); }

        private string WriteXml(string digest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("CulturalFestivalCalendar");
                writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (CulturalFestivalEvent item in events)
                {
                    CulturalFestivalRequest r = item.Request;
                    writer.WriteStartElement("Festival");
                    writer.WriteAttributeString("year", Number(r.Year));
                    writer.WriteAttributeString("season", Number(r.Season));
                    writer.WriteAttributeString("culture", r.Culture);
                    writer.WriteAttributeString("preferredDay", Number(r.PreferredDay));
                    writer.WriteAttributeString("baseDemand", Number(r.BaseDemand));
                    foreach (string guest in r.Guests)
                    {
                        writer.WriteStartElement("Guest"); writer.WriteAttributeString("culture", guest); writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        private static string Number(int number) { return number.ToString(CultureInfo.InvariantCulture); }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static CulturalFestivalCalendarModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is empty.", "xml");
            if (xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported content.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 1000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader text = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(text, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            foreach (XmlNode node in document.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.XmlDeclaration)
                    throw new FormatException("Unexpected document content.");
            CheckElement(root, "CulturalFestivalCalendar", new string[] { "version", "sha256" });
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported calendar version.");
            List<CulturalFestivalRequest> requests = new List<CulturalFestivalRequest>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement element = node as XmlElement;
                CheckElement(element, "Festival", new string[] { "year", "season", "culture", "preferredDay", "baseDemand" });
                List<string> guests = new List<string>();
                foreach (XmlNode child in element.ChildNodes)
                {
                    if (child.NodeType == XmlNodeType.Whitespace) continue;
                    XmlElement guest = child as XmlElement;
                    CheckElement(guest, "Guest", new string[] { "culture" });
                    if (guest.HasChildNodes) throw new FormatException("Guest must be empty.");
                    guests.Add(guest.GetAttribute("culture"));
                }
                requests.Add(new CulturalFestivalRequest(ParseNumber(element, "year"), ParseNumber(element, "season"),
                    element.GetAttribute("culture"), ParseNumber(element, "preferredDay"), ParseNumber(element, "baseDemand"), guests));
                if (requests.Count > 240) throw new FormatException("Too many festivals.");
            }
            CulturalFestivalCalendarModel result = new CulturalFestivalCalendarModel(requests);
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest, StringComparison.Ordinal))
                throw new FormatException("Calendar digest mismatch.");
            return result;
        }

        private static int ParseNumber(XmlElement element, string attribute)
        {
            int value;
            string text = element.GetAttribute(attribute);
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) || Number(value) != text)
                throw new FormatException("Invalid integer: " + attribute);
            return value;
        }

        private static void CheckElement(XmlElement element, string name, string[] attributes)
        {
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != attributes.Length)
                throw new FormatException("Unexpected XML element or attributes: " + name);
            foreach (string attribute in attributes)
                if (!element.HasAttribute(attribute)) throw new FormatException("Missing attribute: " + attribute);
        }
    }
}
