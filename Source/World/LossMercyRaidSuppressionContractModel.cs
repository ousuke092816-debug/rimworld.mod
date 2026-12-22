using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
namespace Inheritance.World {
 public sealed class LossMercyLoss {
  public string PersonId { get; private set; } public long Tick { get; private set; }
  public LossMercyLoss(string personId, long tick) {
   if (personId == null) throw new ArgumentNullException("personId");
   if (personId.Length == 0 || personId.Trim() != personId) throw new ArgumentException("Invalid person ID.");
   XmlConvert.VerifyXmlChars(personId); if (tick < 0) throw new ArgumentOutOfRangeException("tick"); PersonId = personId; Tick = tick;
  }
 }
 public sealed class LossMercyRaidSuppressionContractModel {
  public const long LossWindowTicks = 60000, SuppressionTicks = 180000;
  readonly ReadOnlyCollection<LossMercyLoss> losses; readonly ReadOnlyCollection<string> dlcs;
  public long CurrentTick { get; private set; } public IList<LossMercyLoss> Losses { get { return losses; } } public IList<string> Dlcs { get { return dlcs; } }
  public long? LastTriggerTick { get; private set; }
  public bool IsSuppressed { get { return LastTriggerTick.HasValue && CurrentTick - LastTriggerTick.Value < SuppressionTicks; } }
  public LossMercyRaidSuppressionContractModel(long currentTick, IEnumerable<LossMercyLoss> losses, IEnumerable<string> dlcs) {
   if (currentTick < 0) throw new ArgumentOutOfRangeException("currentTick"); if (losses == null) throw new ArgumentNullException("losses"); if (dlcs == null) throw new ArgumentNullException("dlcs");
   List<LossMercyLoss> entries = new List<LossMercyLoss>(); HashSet<string> persons = new HashSet<string>(StringComparer.Ordinal);
   foreach (LossMercyLoss loss in losses) { if (loss == null) throw new ArgumentException("Null loss."); if (loss.Tick > currentTick) throw new ArgumentException("Future loss."); if (!persons.Add(loss.PersonId)) throw new ArgumentException("Duplicate person."); entries.Add(new LossMercyLoss(loss.PersonId, loss.Tick)); }
   entries.Sort(delegate(LossMercyLoss a, LossMercyLoss b) { int n = a.Tick.CompareTo(b.Tick); return n != 0 ? n : StringComparer.Ordinal.Compare(a.PersonId, b.PersonId); });
   List<string> editions = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
   foreach (string dlc in dlcs) { if (dlc == null) throw new ArgumentException("Null DLC."); if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC."); if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC."); editions.Add(dlc); }
   editions.Sort(StringComparer.Ordinal); CurrentTick = currentTick; this.losses = entries.AsReadOnly(); this.dlcs = editions.AsReadOnly();
   for (int i = 1; i < entries.Count; i++) if (entries[i].Tick - entries[i - 1].Tick <= LossWindowTicks) LastTriggerTick = entries[i].Tick;
  }
  public string ToXml() {
   StringBuilder output = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.NewLineHandling = NewLineHandling.Entitize;
   using (XmlWriter writer = XmlWriter.Create(output, settings)) { writer.WriteStartElement("lossMercy"); writer.WriteAttributeString("tick", CurrentTick.ToString(CultureInfo.InvariantCulture));
    foreach (string dlc in dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
    foreach (LossMercyLoss loss in losses) { writer.WriteStartElement("loss"); writer.WriteAttributeString("person", loss.PersonId); writer.WriteAttributeString("tick", loss.Tick.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement(); } writer.WriteEndElement(); }
   return output.ToString();
  }
  public string Sha256Digest() { using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(ToXml())); StringBuilder result = new StringBuilder(64); foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return result.ToString(); } }
  static long ParseTick(string value) { long tick; if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out tick) || tick < 0) throw new FormatException("Invalid tick."); return tick; }
  public static LossMercyRaidSuppressionContractModel FromXml(string xml) {
   if (xml == null) throw new ArgumentNullException("xml"); XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
   XmlDocument document = new XmlDocument(); document.XmlResolver = null; using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
   XmlElement root = document.DocumentElement; if (root == null || root.Name != "lossMercy" || root.Attributes.Count != 1 || !root.HasAttribute("tick")) throw new FormatException("Invalid root.");
   List<LossMercyLoss> losses = new List<LossMercyLoss>(); List<string> dlcs = new List<string>();
   foreach (XmlNode node in root.ChildNodes) { if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue; XmlElement element = node as XmlElement; if (element == null || element.HasChildNodes) throw new FormatException("Invalid entry.");
    if (element.Name == "dlc" && element.Attributes.Count == 1 && element.HasAttribute("name")) dlcs.Add(element.GetAttribute("name"));
    else if (element.Name == "loss" && element.Attributes.Count == 2 && element.HasAttribute("person") && element.HasAttribute("tick")) losses.Add(new LossMercyLoss(element.GetAttribute("person"), ParseTick(element.GetAttribute("tick")))); else throw new FormatException("Invalid entry."); }
   return new LossMercyRaidSuppressionContractModel(ParseTick(root.GetAttribute("tick")), losses, dlcs);
  }
 }
}
