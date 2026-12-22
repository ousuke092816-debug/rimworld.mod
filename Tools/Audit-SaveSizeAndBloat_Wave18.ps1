param([string]$ReportPath = (Join-Path $PSScriptRoot '..\work\codex-terra-wave18\782a-SaveBloatAuditReport.md'))
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$dirs = @('work\stage2-legacy-save-1219','work\stage5-scenarios-1219','work\stage6-swarm-1219')
$files = @(foreach ($d in $dirs) { Get-ChildItem -LiteralPath (Join-Path $root $d) -Filter '*.rws' -Recurse -File }) | Sort-Object FullName
if ($files.Count -eq 0) { throw 'No save files found.' }
$code = @'
using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Collections.Generic;
public static class Wave18SaveAudit {
    public static string Inspect(string path, string relative) {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        doc.PreserveWhitespace = true;
        using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (XmlReader reader = XmlReader.Create(stream, settings)) { doc.Load(reader); }
        XmlNodeList nodes = doc.SelectNodes("//*[@Class]");
        long total = new FileInfo(path).Length;
        long topBytes = 0;
        int count = 0;
        StringBuilder detail = new StringBuilder();
        foreach (XmlNode node in nodes) {
            string type = node.Attributes["Class"].Value;
            if (!type.StartsWith("Inheritance.", StringComparison.Ordinal)) continue;
            count++;
            long bytes = Encoding.UTF8.GetByteCount(node.OuterXml);
            bool nested = false;
            for (XmlNode p = node.ParentNode; p != null; p = p.ParentNode) {
                if (p.Attributes != null && p.Attributes["Class"] != null && p.Attributes["Class"].Value.StartsWith("Inheritance.", StringComparison.Ordinal)) { nested = true; break; }
            }
            if (!nested) topBytes += bytes;
            List<string> lists = new List<string>();
            FindLists(node, node, "", lists);
            detail.Append("| ").Append(relative.Replace("|", "\\|" )).Append(" | ").Append(type.Replace("|", "\\|" )).Append(" | ").Append(bytes).Append(" | ").Append(nested ? "nested" : "top").Append(" | ").Append(lists.Count == 0 ? "-" : String.Join("; ", lists.ToArray()).Replace("|", "\\|" )).AppendLine(" |");
        }
        StringBuilder result = new StringBuilder();
        result.Append("| ").Append(relative.Replace("|", "\\|")).Append(" | ").Append(total).Append(" | ").Append(count).Append(" | ").Append(topBytes).Append(" | ").Append(((double)topBytes * 100.0 / total).ToString("F4", System.Globalization.CultureInfo.InvariantCulture)).AppendLine("% |");
        result.AppendLine("<!--DETAIL-->");
        result.Append(detail);
        return result.ToString();
    }
    private static void FindLists(XmlNode root, XmlNode node, string path, List<string> lists) {
        if (node != root && node.Attributes != null && node.Attributes["Class"] != null && node.Attributes["Class"].Value.StartsWith("Inheritance.", StringComparison.Ordinal)) return;
        string next = path + "/" + node.Name;
        int n = 0;
        foreach (XmlNode child in node.ChildNodes) if (child.NodeType == XmlNodeType.Element && child.Name == "li") n++;
        if (n > 0) lists.Add(next + "=" + n);
        foreach (XmlNode child in node.ChildNodes) if (child.NodeType == XmlNodeType.Element) FindLists(root, child, next, lists);
    }
}
'@
$parameters = New-Object System.CodeDom.Compiler.CompilerParameters
$parameters.CompilerOptions = '/langversion:5 /warnaserror+'
$parameters.ReferencedAssemblies.Add('System.Xml.dll') | Out-Null
Add-Type -TypeDefinition $code -CompilerParameters $parameters
$summary = New-Object 'System.Collections.Generic.List[string]'
$details = New-Object 'System.Collections.Generic.List[string]'
foreach ($file in $files) {
    $relative = $file.FullName.Substring($root.Length + 1).Replace('\','/')
    $before = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $result = [Wave18SaveAudit]::Inspect($file.FullName, $relative)
    $after = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    if ($before -ne $after) { throw "Input changed during analysis: $relative" }
    $parts = $result -split '<!--DETAIL-->\r?\n', 2
    $summary.Add($parts[0].TrimEnd())
    $details.Add($parts[1].TrimEnd())
    Write-Host "Audited $relative"
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 18 save size audit')
$lines.Add('')
$lines.Add('Read-only XML inspection. DTD prohibited; external resolution disabled. Source hashes matched before and after each inspection.')
$lines.Add('Components are XML elements with a Class attribute beginning Inheritance.; this includes support types and excludes data without that marker. Counts are instances, not distinct component types.')
$lines.Add('Sizes are UTF-8 byte counts of System.Xml OuterXml with preserved whitespace, not exact source byte ranges. Top-level totals exclude nested marked elements to avoid double counting. Percent divides that estimate by original file bytes.')
$lines.Add('List counts are direct li children of each nonempty container, relative to its component; repeated paths represent separate containers. Empty lists and alternate encodings are not detected. Counts alone cannot prove whether growth is bounded or unbounded; source-level review and longer comparable saves are needed. No bloat PASS is claimed.')
$lines.Add('')
$lines.Add('| Save | File bytes | Marked instances | Top-level estimated bytes | Estimated share |')
$lines.Add('|---|---:|---:|---:|---:|')
$lines.AddRange([string[]]$summary.ToArray())
$lines.Add('')
$lines.Add('## Component instances and observed lists')
$lines.Add('')
$lines.Add('| Save | Type | Estimated bytes | Scope | List path=count |')
$lines.Add('|---|---|---:|---|---|')
$lines.AddRange([string[]]$details.ToArray())
$out = [IO.Path]::GetFullPath($ReportPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($out)) | Out-Null
[IO.File]::WriteAllLines($out, $lines.ToArray(), (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Report: $out; saves: $($files.Count)"
