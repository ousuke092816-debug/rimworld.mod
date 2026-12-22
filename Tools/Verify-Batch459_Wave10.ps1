$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261219-wave10'
$report = Join-Path $work '459b-Verification.md'
$out = Join-Path $root 'work\build-codex-w10\b-459b'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
try {
    $source = Join-Path $root 'Source\Colony\RimWorld17MapComp_CityLandmarkBonus.cs'
    $stub = @'
using System;
using System.Collections.Generic;
namespace Verse {
 public enum ThingCategory { Building, Item }
 public enum LoadSaveMode { Saving, PostLoadInit }
 public class ModContentPack { public string PackageId; }
 public class ThingDef { public string defName; public ThingCategory category; public ModContentPack modContentPack; }
 public class Thing { public ThingDef def; public bool Destroyed; public bool Spawned; public Map Map; }
 public class ListerThings { public List<Thing> AllThings = new List<Thing>(); }
 public class Map { public ListerThings listerThings = new ListerThings(); }
 public class MapComponent { protected Map map; public MapComponent(Map m) { map=m; } public virtual void ExposeData() {} public virtual void MapComponentTick() {} }
 public static class Scribe { public static LoadSaveMode mode; }
 public static class Scribe_Values { public static List<string> Keys = new List<string>(); public static void Look(ref int value, string key, int fallback) { Keys.Add(key); } }
 public class TickManager { public int TicksGame; }
 public static class Find { public static TickManager TickManager; }
}
public static class LandmarkChecks {
 static void Check(bool value, string message) { if (!value) throw new Exception(message); }
 static Verse.Thing Building(Verse.Map map, string name, string package) { return new Verse.Thing { Map=map, Spawned=true, def=new Verse.ThingDef { defName=name, category=Verse.ThingCategory.Building, modContentPack=new Verse.ModContentPack { PackageId=package } } }; }
 public static string Run() {
  string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
  Verse.Map map = new Verse.Map();
  Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus component = new Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus(map);
  for (int i=0; i<6; i++) { string name="INH_Arch_"+cultures[i]+"_Building"; Check(Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus.CultureIndex(name)==i, "culture index"); map.listerThings.AllThings.Add(Building(map,name,"base")); }
  Check(Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus.CultureIndex(null)==-1, "null index");
  Check(Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus.CultureIndex("INH_Arch_Forge")==-1, "bare prefix");
  Check(component.Refresh(), "refresh");
  for (int i=0; i<6; i++) { var bonus=component.GetBonus(cultures[i]); Check(bonus.Count==1 && Math.Abs(bonus.Comfort-1.07f)<0.0001f && bonus.Comfort==bonus.Beauty && bonus.Beauty==bonus.Insulation, "synergy"); }
  Check(Math.Abs(Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus.CalculateBonus(20,6).Comfort-1.25f)<0.0001f, "cap");
  Check(Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus.CalculateBonus(0,0).Comfort==1f, "empty");
  bool rejected=false; try { Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus.CalculateBonus(-1,0); } catch (ArgumentOutOfRangeException) { rejected=true; } Check(rejected,"negative");
  rejected=false; try { Inheritance.Colony.RimWorld17MapComp_CityLandmarkBonus.CalculateBonus(1,0); } catch (ArgumentOutOfRangeException) { rejected=true; } Check(rejected,"diversity");
  Verse.Scribe_Values.Keys.Clear(); component.ExposeData(); Check(Verse.Scribe_Values.Keys.Count==6,"key count"); for (int i=0; i<6; i++) Check(Verse.Scribe_Values.Keys[i]=="INH_LandmarkMap_"+cultures[i],"scribe key");
  map.listerThings.AllThings.Add(Building(map,"INH_Arch_Forge_X","ludeon.rimworld.anomaly")); rejected=false; try { component.Refresh(); } catch (ArgumentException) { rejected=true; } Check(rejected,"anomaly rejection"); Check(component.GetBonus("Forge").Count==1,"atomic refresh");
  return "six cultures, base refresh, synergy, caps, input validation, six Scribe keys, Anomaly rejection and atomic refresh";
 }
}
'@
    $stubPath = Join-Path $work '459b-test-stubs.cs'
    [IO.File]::WriteAllText($stubPath, $stub, (New-Object System.Text.UTF8Encoding($false)))
    $testDll = Join-Path $work '459b-tests.dll'
    $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $diagnostics = @(& $csc /nologo /target:library /langversion:5 /warnaserror+ "/out:$testDll" $stubPath $source 2>&1)
    if ($LASTEXITCODE -ne 0 -or $diagnostics.Count -ne 0) { throw "Test compilation failed: $diagnostics" }
    Add-Type -Path $testDll
    $result = [LandmarkChecks]::Run()
    $lines.Add("- C# 5 /warnaserror+ isolated checks: PASS ($result).")
    $text = [IO.File]::ReadAllText($source)
    if ($text -match 'Inheritance\.World|using\s+.*World\s*;') { throw 'World reference in target source' }
    $lines.Add('- Target source World namespace references: 0 (text check).')
    $buildLog = Join-Path $work '459b-build.log'
    $build = Join-Path $root 'Build\Build-1.7.ps1'
    $output = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $build -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() })
    $code = $LASTEXITCODE
    if ($code -ne 0 -and ($output -join "`n") -match 'being used by another process|access.*denied|sharing violation') {
        Start-Sleep -Seconds 3
        $output = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $build -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() })
        $code = $LASTEXITCODE
    }
    [IO.File]::WriteAllLines($buildLog, [string[]]$output, (New-Object System.Text.UTF8Encoding($false)))
    if ($code -ne 0 -or ($output -join "`n") -match '(?im)\b(warning|error)\s+(CS\d+|:)') { throw "Build failed or produced diagnostics; see $buildLog" }
    $dll = Join-Path $out 'Inheritance.Colony.dll'
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
    $refs = @($assembly.GetReferencedAssemblies() | ForEach-Object { $_.Name })
    if ($refs -contains 'Inheritance.World') { throw 'Colony DLL references World' }
    $lines.Add('- Built Colony assembly reference to Inheritance.World: 0.')
    $lines.Add('- Dedicated Core / World / Colony build: exit 0; compiler warnings 0, errors 0. See 459b-build.log.')
    $lines.Add('- Scope: isolated stubs and build metadata; in-game save/load and DLC matrix were not exercised.')
    [IO.File]::WriteAllLines($report, [string[]](@('# Batch 459b verification', '', 'PASS') + $lines.ToArray()), (New-Object System.Text.UTF8Encoding($false)))
    Write-Output "PASS: $report"
    exit 0
} catch {
    $lines.Add("- Failure: $($_.Exception.Message)")
    [IO.File]::WriteAllLines($report, [string[]](@('# Batch 459b verification', '', 'FAIL') + $lines.ToArray()), (New-Object System.Text.UTF8Encoding($false)))
    Write-Error $_
    exit 1
}
