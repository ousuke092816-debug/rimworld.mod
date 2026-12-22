[CmdletBinding()]
param(
    [string]$RimWorldDataDir = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data",
    [string]$ReportJsonPath = "C:\Inheritance\work\vanilla-175036-crosscheck.json"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $RimWorldDataDir)) {
    throw "RimWorld Data directory not found: $RimWorldDataDir"
}

$coreXml = @(Get-ChildItem -LiteralPath (Join-Path $RimWorldDataDir "Core\Defs") -Recurse -Filter "*.xml" -File | ForEach-Object { $_.FullName })
$dlcRoots = @("Core", "Royalty", "Ideology", "Biotech", "Odyssey")
$allXml = @()
foreach ($d in $dlcRoots) {
    $p = Join-Path $RimWorldDataDir ($d + "\Defs")
    if (Test-Path -LiteralPath $p) {
        $allXml += @(Get-ChildItem -LiteralPath $p -Recurse -Filter "*.xml" -File | ForEach-Object { $_.FullName })
    }
}

$checks = @(
    @{ Scope = "Core"; Symbol = "BuildingBase"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "BaseMeleeWeapon_Sharp_Quality"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "BaseMeleeWeapon_Blunt_Quality"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "BaseHumanMakeableGun"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "ApparelMakeableBase"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "ResourceBase"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "BasePawn"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "OutlanderFactionBase"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "InsectKindBase"; Kind = "ParentName" },
    @{ Scope = "Core"; Symbol = "StaticWorldObjectBase"; Kind = "ParentName" },
    @{ Scope = "All";  Symbol = "SpaceBase"; Kind = "ParentName(Odyssey)" },
    @{ Scope = "Core"; Symbol = "RoomRoleWorker_None"; Kind = "WorkerClass" },
    @{ Scope = "Core"; Symbol = "QuestNode_Sequence"; Kind = "QuestNode" },
    @{ Scope = "Core"; Symbol = "QuestNode_End"; Kind = "QuestNode" },
    @{ Scope = "Core"; Symbol = "ScenPart_ConfigPage_ConfigureStartingPawns"; Kind = "ScenPart" },
    @{ Scope = "Core"; Symbol = "ScenPart_PlayerPawnsArriveMethod"; Kind = "ScenPart" },
    @{ Scope = "Core"; Symbol = "ScenPart_StartingThing_Defined"; Kind = "ScenPart" },
    @{ Scope = "Core"; Symbol = "Things/Building/Misc/DropBeacon"; Kind = "TexPath(Graphic_Single)" },
    @{ Scope = "Core"; Symbol = "Things/Item/Equipment/WeaponRanged/BoltActionRifle"; Kind = "TexPath(Graphic_Single)" },
    @{ Scope = "Core"; Symbol = "Things/Item/Equipment/WeaponMelee/Club"; Kind = "TexPath(Graphic_Single)" },
    @{ Scope = "Core"; Symbol = "Things/Pawn/Humanlike/Apparel/Duster/Duster"; Kind = "TexPath(Graphic_Single)" },
    @{ Scope = "Core"; Symbol = "Things/Item/Resource/ComponentIndustrial"; Kind = "TexPath(Graphic_StackCount)" },
    @{ Scope = "Core"; Symbol = "Shot_BoltActionRifle"; Kind = "SoundDef" },
    @{ Scope = "Core"; Symbol = "Bullet_BoltActionRifle"; Kind = "ProjectileDef" },
    @{ Scope = "Core"; Symbol = "ConstructMetal"; Kind = "EffecterDef" },
    @{ Scope = "Core"; Symbol = "ConstructWood"; Kind = "EffecterDef" },
    @{ Scope = "Core"; Symbol = "World/WorldObjects/Expanding/Town"; Kind = "TexPath" },
    @{ Scope = "Core"; Symbol = "World/WorldObjects/TribalSettlement"; Kind = "TexPath" },
    @{ Scope = "Core"; Symbol = "World/WorldObjects/Sites/Outpost"; Kind = "TexPath" },
    @{ Scope = "Core"; Symbol = "World/WorldObjects/Expanding/Sites/Outpost"; Kind = "TexPath" },
    @{ Scope = "Core"; Symbol = "Things/Pawn/Animal/Megaspider/Megaspider"; Kind = "TexPath" },
    @{ Scope = "Core"; Symbol = "Things/Pawn/Animal/Megaspider/Dessicated_Megaspider"; Kind = "TexPath" },
    @{ Scope = "Core"; Symbol = "NamerSettlementOutlander"; Kind = "RulePackDef" },
    @{ Scope = "Core"; Symbol = "Tale_SinglePawn"; Kind = "TaleClass" },
    @{ Scope = "Core"; Symbol = "HediffWithComps"; Kind = "HediffClass" },
    @{ Scope = "All";  Symbol = "RoyalTitleAwardWorker_Instant"; Kind = "RoyaltyWorker" },
    @{ Scope = "All";  Symbol = "UI/Issues/Charity"; Kind = "IdeologyIcon" },
    @{ Scope = "All";  Symbol = "UI/Icons/Rituals/RitualFestival"; Kind = "IdeologyIcon" },
    @{ Scope = "All";  Symbol = "CelebrationPartyChat"; Kind = "IdeologyRitual" },
    @{ Scope = "All";  Symbol = "UI/Memes/Collectivist"; Kind = "IdeologyIcon" },
    @{ Scope = "All";  Symbol = "TattoBodyBuddhist"; Kind = "IdeologyStyleTag" },
    @{ Scope = "All";  Symbol = "UI/Icons/Genes/Gene_Bloodfeeder"; Kind = "BiotechIcon" },
    @{ Scope = "All";  Symbol = "UI/Icons/Xenotypes/Baseliner"; Kind = "BiotechIcon" },
    @{ Scope = "All";  Symbol = "World/WorldObjects/Expanding/SettlementPlatform"; Kind = "OdysseyTexPath" }
)

$results = New-Object System.Collections.Generic.List[object]
$missing = 0
foreach ($c in $checks) {
    $pool = if ($c.Scope -eq "Core") { $coreXml } else { $allXml }
    $hit = Select-String -Path $pool -SimpleMatch $c.Symbol | Select-Object -First 1
    $ok = ($null -ne $hit)
    if (-not $ok) { $missing++ }
    $results.Add([pscustomobject]@{
        Symbol = $c.Symbol
        Scope  = $c.Scope
        Kind   = $c.Kind
        Found  = $ok
        Source = if ($ok) { "$($hit.Filename):$($hit.LineNumber)" } else { "MISSING" }
    })
}

$summary = [pscustomobject]@{
    CheckedAtUtc = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    RimWorldDataDir = $RimWorldDataDir
    CoreXmlCount = $coreXml.Count
    TotalXmlCountExcludingAnomaly = $allXml.Count
    ChecksTotal = $checks.Count
    MissingCount = $missing
    Passed = ($missing -eq 0)
    Results = $results
}

New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ReportJsonPath) | Out-Null
$summary | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $ReportJsonPath -Encoding UTF8

Write-Output ("VANILLA_CROSSCHECK total={0} missing={1} passed={2} coreXml={3} allXml={4}" -f $checks.Count, $missing, ($missing -eq 0), $coreXml.Count, $allXml.Count)
if ($missing -gt 0) {
    foreach ($r in ($results | Where-Object { -not $_.Found })) {
        Write-Output ("  MISS [{0}/{1}] {2}" -f $r.Scope, $r.Kind, $r.Symbol)
    }
    exit 1
}
