using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Inheritance.DevTools.TokenLogs
{
    public sealed class FilePin { public string Name { get; set; } public long Bytes { get; set; } public string SHA256 { get; set; } }
    public sealed class Template
    {
        public int Id { get; set; } public string[] PartsBase64 { get; set; } public string[] Slots { get; set; }
        public int Count { get; set; } public int FirstLine { get; set; } public int LastLine { get; set; }
        public string Preview { get; set; } public bool PreviewTruncated { get; set; }
    }
    public sealed class Occurrence
    {
        public int Line { get; set; } public int TemplateId { get; set; }
        public string[] ValuesBase64 { get; set; } public string EndingBase64 { get; set; }
    }
    public sealed class Manifest
    {
        public string Format { get; set; } public string SourcePath { get; set; }
        public long SourceBytes { get; set; } public string SourceSHA256 { get; set; }
        public int LineCount { get; set; } public int TemplateCount { get; set; }
        public FilePin[] Files { get; set; } public bool RoundTripBytesVerified { get; set; }
        public bool NativeTestPassed { get; set; }
    }
    public sealed class Verification
    {
        public string Status { get; set; } public string SHA256 { get; set; } public long Bytes { get; set; }
        public int Lines { get; set; } public int Templates { get; set; } public bool NativeTestPassed { get; set; }
    }
    public static class TokenLogIndex
    {
        const string Format = "inheritance-lossless-log-index-v1";
        const int MaximumBytes = 64 * 1024 * 1024;
        static readonly Encoding BytesAsText = Encoding.Latin1;
        static readonly Regex Variables = new Regex(@"(?<time>^\d{2}:\d{2}:\d{2})(?=\s)|(?<address>\b0x[0-9a-fA-F]+\b)", RegexOptions.CultureInvariant);
        static readonly JsonSerializerOptions Pretty = new JsonSerializerOptions { WriteIndented = true };
        static void Need(bool ok, string why) { if (!ok) throw new InvalidDataException(why); }
        static string Full(string path) { return Path.GetFullPath(path); }
        static void NoLinks(string path)
        {
            for (string at = Full(path); !String.IsNullOrEmpty(at); at = Path.GetDirectoryName(at))
            {
                if (File.Exists(at) || Directory.Exists(at))
                    Need((File.GetAttributes(at) & FileAttributes.ReparsePoint) == 0, "Reparse point refused: " + at);
            }
        }
        static string Hash(byte[] bytes) { return Convert.ToHexString(SHA256.HashData(bytes)); }
        static byte[] Read(string path)
        {
            NoLinks(path);
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Need(f.Length <= MaximumBytes, "Log/index file exceeds 64 MiB; no truncation performed");
                using (var m = new MemoryStream()) { f.CopyTo(m); return m.ToArray(); }
            }
        }
        static string B64(string bytes) { return Convert.ToBase64String(BytesAsText.GetBytes(bytes)); }
        static void New(string path, byte[] bytes)
        {
            Need(bytes.Length <= MaximumBytes, "Index file exceeds 64 MiB; no truncation performed");
            NoLinks(path);
            using (var f = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { f.Write(bytes, 0, bytes.Length); f.Flush(true); }
        }
        static void Json<T>(string path, T value) { New(path, Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, Pretty))); }
        static FilePin Pin(string directory, string name)
        {
            var b = Read(Path.Combine(directory, name)); return new FilePin { Name = name, Bytes = b.Length, SHA256 = Hash(b) };
        }
        public static Manifest Build(string sourcePath, string outputDirectory)
        {
            sourcePath = Full(sourcePath); outputDirectory = Full(outputDirectory); NoLinks(sourcePath); NoLinks(outputDirectory);
            Need(!Directory.Exists(outputDirectory) && !File.Exists(outputDirectory), "Use a new output directory; prior evidence is retained");
            var source = Read(sourcePath); string raw = BytesAsText.GetString(source);
            var templates = new List<Template>(); var map = new Dictionary<string, Template>(StringComparer.Ordinal);
            var occurrences = new List<Occurrence>(); int position = 0, number = 0;
            while (position < raw.Length)
            {
                int end = position; while (end < raw.Length && raw[end] != '\r' && raw[end] != '\n') end++;
                string line = raw.Substring(position, end - position); int next = end;
                if (next < raw.Length) { if (raw[next++] == '\r' && next < raw.Length && raw[next] == '\n') next++; }
                string ending = raw.Substring(end, next - end); position = next; number++;
                Need(number <= 250000, "Log exceeds 250000 lines; no truncation performed");
                var parts = new List<string>(); var values = new List<string>(); var slots = new List<string>(); var preview = new StringBuilder(); int at = 0;
                foreach (Match match in Variables.Matches(line))
                {
                    string piece = line.Substring(at, match.Index - at); parts.Add(B64(piece)); values.Add(B64(match.Value));
                    string kind = match.Groups["time"].Success ? "time" : "address"; slots.Add(kind);
                    preview.Append(Encoding.UTF8.GetString(BytesAsText.GetBytes(piece))).Append('{').Append(kind).Append('}'); at = match.Index + match.Length;
                }
                string tail = line.Substring(at); parts.Add(B64(tail)); preview.Append(Encoding.UTF8.GetString(BytesAsText.GetBytes(tail)));
                string key = String.Join("|", parts) + "#" + String.Join(",", slots); Template template;
                if (!map.TryGetValue(key, out template))
                {
                    string shown = Regex.Replace(preview.ToString(), @"[\x00-\x08\x0B\x0C\x0E-\x1F]", m => "\\x" + ((int)m.Value[0]).ToString("X2"));
                    template = new Template { Id = templates.Count + 1, PartsBase64 = parts.ToArray(), Slots = slots.ToArray(), FirstLine = number, PreviewTruncated = shown.Length > 350, Preview = shown.Length > 350 ? shown.Substring(0, 350) + "… [preview only; use -Line for the original]" : shown };
                    map.Add(key, template); templates.Add(template);
                }
                template.Count++; template.LastLine = number;
                occurrences.Add(new Occurrence { Line = number, TemplateId = template.Id, ValuesBase64 = values.ToArray(), EndingBase64 = B64(ending) });
            }
            Directory.CreateDirectory(outputDirectory);
            Json(Path.Combine(outputDirectory, "Templates.json"), templates);
            var occurrenceText = new StringBuilder(); foreach (var o in occurrences) occurrenceText.Append(JsonSerializer.Serialize(o)).Append('\n');
            New(Path.Combine(outputDirectory, "Occurrences.jsonl"), Encoding.UTF8.GetBytes(occurrenceText.ToString()));
            var summary = new StringBuilder("# Lossless log index\n\nNavigation only; not a test PASS or a substitute for formal raw review.\nUTF-8 previews may replace undecodable bytes; base64 parts/values preserve the exact original bytes.\n\n");
            summary.Append("Source SHA256: ").Append(Hash(source)).Append("\nLines: ").Append(number).Append("; templates: ").Append(templates.Count).Append("\n\n");
            foreach (var t in templates) summary.Append("[").Append(t.Id).Append("] count=").Append(t.Count).Append(" first=").Append(t.FirstLine).Append(" last=").Append(t.LastLine).Append(" ").Append(t.Preview.Replace("\n", "\\n").Replace("\r", "\\r")).Append('\n');
            New(Path.Combine(outputDirectory, "Summary.md"), Encoding.UTF8.GetBytes(summary.ToString()));
            var manifest = new Manifest { Format = Format, SourcePath = sourcePath, SourceBytes = source.Length, SourceSHA256 = Hash(source), LineCount = number, TemplateCount = templates.Count, Files = new[] { Pin(outputDirectory, "Templates.json"), Pin(outputDirectory, "Occurrences.jsonl"), Pin(outputDirectory, "Summary.md") }, NativeTestPassed = false };
            var restored = Rebuild(templates.ToArray(), occurrences.ToArray(), number);
            Need(source.SequenceEqual(restored), "Internal byte reconstruction failed");
            Need(Read(sourcePath).SequenceEqual(source), "Source changed during indexing");
            manifest.RoundTripBytesVerified = true; Json(Path.Combine(outputDirectory, "Manifest.json"), manifest); return manifest;
        }
        static byte[] Rebuild(Template[] templates, Occurrence[] occurrences, int lines)
        {
            Need(occurrences.Length == lines && templates.Select(t => t.Id).SequenceEqual(Enumerable.Range(1, templates.Length)), "Index identity/count mismatch");
            var map = templates.ToDictionary(t => t.Id); var counts = templates.ToDictionary(t => t.Id, t => 0);
            using (var result = new MemoryStream())
            {
                int number = 0;
                foreach (var o in occurrences)
                {
                    Need(o.Line == ++number && map.ContainsKey(o.TemplateId), "Occurrence sequence/template mismatch");
                    var t = map[o.TemplateId]; Need(t.PartsBase64.Length == t.Slots.Length + 1 && o.ValuesBase64.Length == t.Slots.Length, "Template variable shape mismatch");
                    counts[t.Id]++;
                    for (int i = 0; i < t.PartsBase64.Length; i++)
                    {
                        var b = Convert.FromBase64String(t.PartsBase64[i]); result.Write(b, 0, b.Length);
                        if (i < o.ValuesBase64.Length) { b = Convert.FromBase64String(o.ValuesBase64[i]); result.Write(b, 0, b.Length); }
                    }
                    var e = Convert.FromBase64String(o.EndingBase64); Need(e.Length == 0 || BytesAsText.GetString(e) == "\n" || BytesAsText.GetString(e) == "\r" || BytesAsText.GetString(e) == "\r\n", "Invalid line ending");
                    result.Write(e, 0, e.Length); Need(result.Length <= MaximumBytes, "Reconstructed file exceeds bound");
                }
                foreach (var t in templates) Need(counts[t.Id] == t.Count, "Template occurrence census mismatch");
                return result.ToArray();
            }
        }
        static Tuple<Manifest, Template[], Occurrence[], byte[]> Load(string index)
        {
            index = Full(index); NoLinks(index);
            var manifest = JsonSerializer.Deserialize<Manifest>(Read(Path.Combine(index, "Manifest.json")));
            Need(manifest != null && manifest.Format == Format && manifest.Files != null && manifest.Files.Length == 3 && manifest.RoundTripBytesVerified && !manifest.NativeTestPassed, "Unrecognized index manifest or invalid test claim");
            var expected = new HashSet<string>(new[] { "Templates.json", "Occurrences.jsonl", "Summary.md" }, StringComparer.Ordinal);
            foreach (var pin in manifest.Files) { Need(expected.Remove(pin.Name), "Unexpected/duplicate index file"); var actual = Pin(index, pin.Name); Need(actual.Bytes == pin.Bytes && actual.SHA256 == pin.SHA256, "Index file modified: " + pin.Name); }
            var templates = JsonSerializer.Deserialize<Template[]>(Read(Path.Combine(index, "Templates.json")));
            var occurrences = Encoding.UTF8.GetString(Read(Path.Combine(index, "Occurrences.jsonl"))).Split('\n').Where(s => s.Length != 0).Select(s => JsonSerializer.Deserialize<Occurrence>(s)).ToArray();
            Need(templates.Length == manifest.TemplateCount, "Template manifest count mismatch");
            var bytes = Rebuild(templates, occurrences, manifest.LineCount);
            Need(bytes.Length == manifest.SourceBytes && Hash(bytes) == manifest.SourceSHA256, "Reconstructed bytes/hash mismatch");
            return Tuple.Create(manifest, templates, occurrences, bytes);
        }
        public static Verification Verify(string index, string sourcePath)
        {
            var data = Load(index); if (!String.IsNullOrEmpty(sourcePath)) Need(Read(sourcePath).SequenceEqual(data.Item4), "Original source and index differ");
            return new Verification { Status = "EXACT_LOG_BYTES_VERIFIED_ONLY", SHA256 = data.Item1.SourceSHA256, Bytes = data.Item4.Length, Lines = data.Item1.LineCount, Templates = data.Item1.TemplateCount, NativeTestPassed = false };
        }
        public static Verification Restore(string index, string target)
        {
            var data = Load(index); target = Full(target); Need(!String.Equals(target, Full(data.Item1.SourcePath), StringComparison.OrdinalIgnoreCase), "Never overwrite the original log");
            New(target, data.Item4); return Verify(index, target);
        }
        public static string ShowLine(string index, int line)
        {
            var data = Load(index); Need(line >= 1 && line <= data.Item3.Length, "Line outside original log");
            var o = data.Item3[line - 1]; var t = data.Item2.Single(x => x.Id == o.TemplateId); var text = new StringBuilder();
            for (int i = 0; i < t.PartsBase64.Length; i++) { text.Append(Encoding.UTF8.GetString(Convert.FromBase64String(t.PartsBase64[i]))); if (i < o.ValuesBase64.Length) text.Append(Encoding.UTF8.GetString(Convert.FromBase64String(o.ValuesBase64[i]))); }
            return text.ToString();
        }
    }
}
