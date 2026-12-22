[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$base = Join-Path $root 'work\codex-sprint-20261216-wave5\selftest-225'
$audit = Join-Path $root 'Tools\Audit-Wave5UiLayoutAndStateRestore.ps1'
$run = Join-Path $base ([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fffffff') + '-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($run) | Out-Null
$utf8 = New-Object System.Text.UTF8Encoding($false)
$cases = @(
    @{ name='clean'; expected=@(); source=@'
class RimWorld17CleanWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    var oldFont = Text.Font;
    var oldAnchor = Text.Anchor;
    var oldColor = GUI.color;
    try {
      Text.Font = font;
      Text.Anchor = anchor;
      GUI.color = color;
      Widgets.BeginScrollView(rect, ref scroll, view);
      try { Draw(); } finally { Widgets.EndScrollView(); }
    } finally { Text.Font = oldFont; Text.Anchor = oldAnchor; GUI.color = oldColor; }
  }
}
'@ },
    @{ name='masked'; expected=@(); source=@'
class RimWorld17MaskedWindow : Verse.Window {
  object InitialSize;
  void DoWindowContents() {
    string s = "Widgets.BeginScrollView(); Text.Font = broken; }";
    // GUI.color = bad; Widgets.BeginScrollView();
    /* Text.Anchor = bad; { } */
  }
}
'@ },
    @{ name='size'; expected=@('P2|class RimWorld17SizeWindow'); source=@'
class RimWorld17SizeWindow : Window {
  void DoWindowContents() { }
}
'@ },
    @{ name='scroll'; expected=@('P1|Widgets.BeginScrollView'); source=@'
class RimWorld17ScrollWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    Widgets.BeginScrollView(rect, ref scroll, view);
    Draw();
    Widgets.EndScrollView();
  }
}
'@ },
    @{ name='noend'; expected=@('P1|Widgets.BeginScrollView'); source=@'
class RimWorld17NoEndWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    Widgets.BeginScrollView(rect, ref scroll, view);
    try { Draw(); } finally { Cleanup(); }
  }
}
'@ },
    @{ name='safealternative'; expected=@(); source=@'
class RimWorld17SafeAlternativeWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    Widgets.BeginScrollView(rect, ref scroll, view);
    try { Draw(); } catch { throw; } finally { Widgets.EndScrollView(); }
  }
}
'@ },
    @{ name='states'; expected=@('P2|Text.Font = font','P2|Text.Anchor = anchor','P2|GUI.color = color'); source=@'
class RimWorld17StatesWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    Text.Font = font;
    Text.Anchor = anchor;
    GUI.color = color;
  }
}
'@ },
    @{ name='wrongrestore'; expected=@('P2|Text.Font = font'); source=@'
class RimWorld17WrongRestoreWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    var old = Text.Font;
    try { Text.Font = font; } finally { Text.Font = other; }
  }
}
'@ },
    @{ name='width'; expected=@('P2|ButtonText'); source=@'
class RimWorld17WidthWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    Widgets.ButtonText(new Rect(Math.Max(100f, width - 80f), 0, 90f, 20f), label);
  }
}
'@ },
    @{ name='conditionalend'; expected=@('P1|Widgets.BeginScrollView'); source=@'
class RimWorld17ConditionalEndWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    Widgets.BeginScrollView(rect, ref scroll, view);
    try { Draw(); } finally { if (condition) { Widgets.EndScrollView(); } }
  }
}
'@ },
    @{ name='outsidefinally'; expected=@('P2|Text.Font = font'); source=@'
class RimWorld17OutsideFinallyWindow : Window {
  object InitialSize;
  void DoWindowContents() {
    var old = Text.Font;
    try { Draw(); } finally { Text.Font = old; }
    Text.Font = font;
  }
}
'@ }
)
$missing = 0; $unexpected = 0; $errors = 0
$results = New-Object 'System.Collections.Generic.List[string]'
foreach ($case in $cases) {
    $caseRoot = Join-Path $run $case.name
    $sourceDir = Join-Path $caseRoot 'Source'
    $toolsDir = Join-Path $caseRoot 'Tools'
    [IO.Directory]::CreateDirectory($sourceDir) | Out-Null
    [IO.Directory]::CreateDirectory($toolsDir) | Out-Null
    [IO.File]::WriteAllText((Join-Path $sourceDir 'RimWorld17Fixture.cs'), $case.source, $utf8)
    Copy-Item -LiteralPath $audit -Destination (Join-Path $toolsDir 'Audit-Wave5UiLayoutAndStateRestore.ps1')
    try {
        $output = & (Join-Path $toolsDir 'Audit-Wave5UiLayoutAndStateRestore.ps1')
        $report = Join-Path $caseRoot 'work\codex-sprint-20261216-wave5\225-UiLayoutAndStateRestoreAudit.md'
        $raw = [IO.File]::ReadAllText($report)
        $actual = @([regex]::Matches($raw, '(?m)^\| P[12] \|[^\r\n]*') | ForEach-Object { $_.Value })
        $used = New-Object 'bool[]' $actual.Count
        foreach ($expect in $case.expected) {
            $parts = $expect.Split('|'); $found = -1
            for ($i=0; $i -lt $actual.Count; $i++) {
                if (!$used[$i] -and $actual[$i].StartsWith('| ' + $parts[0] + ' |') -and $actual[$i].Contains($parts[1])) { $found=$i; break }
            }
            if ($found -ge 0) { $used[$found]=$true; $results.Add("PASS $($case.name): $expect") }
            else { $missing++; $results.Add("MISS $($case.name): $expect") }
        }
        for ($i=0; $i -lt $actual.Count; $i++) {
            if (!$used[$i]) { $unexpected++; $results.Add("UNEXPECTED $($case.name): $($actual[$i])") }
        }
        if ($case.expected.Count -eq 0 -and $actual.Count -eq 0) { $results.Add("PASS $($case.name): no findings") }
        $results.Add("AUDIT $($case.name): $output")
    } catch { $errors++; $results.Add("ERROR $($case.name): $_") }
}
$results.Add("cases=$($cases.Count) missing=$missing unexpected=$unexpected errors=$errors")
[IO.File]::WriteAllLines((Join-Path $run 'results.txt'), $results, $utf8)
$results | ForEach-Object { Write-Output $_ }
Write-Output "evidence=$run"
if ($missing -or $unexpected -or $errors) { exit 1 }
