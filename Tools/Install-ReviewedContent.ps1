[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputRoot)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Read-StagedXml.ps1"
$source = Join-Path $PSScriptRoot 'ReviewedContent'
$files = @(Get-ChildItem -LiteralPath $source -Filter '*.xml' -File -Recurse)
$targets = @{}
foreach ($file in $files) {
    $relative = $file.FullName.Substring($source.Length+1)
    $targets.Add((Join-Path $OutputRoot $relative), $file.FullName)
}
$used = @{}
$keys = @{ English=@{}; Japanese=@{} }
$defs = @{}
$challenges = @('INH_Scenario_Challenge01_SwarmLastStand',
    'INH_W17_748a_LoneNomadHeir',
    'INH_W17_749a_SixNationMerchant',
    'INH_Challenge04_OrbitalRuinHunters_750a',
    'INH_W17_751a_CenturyDynasty',
    'INH_W17_752a_SixCulturesUnited')
$compat = @{
    'Core/HAR' = @('erdelf.HumanoidAlienRaces','Humanoid Alien Races',4)
    'Core/CE' = @('CETeam.CombatExtended','Combat Extended',12)
    'World/CE' = @('CETeam.CombatExtended','Combat Extended',2)
    'Core/Hygiene' = @('Dubwise.DubsBadHygiene','Dubs Bad Hygiene',1)
    'World/RimHUD' = @('Jaxe.RimHUD','RimHUD',2)
    'World/VEF' = @('OskarPotocki.VanillaFactionsExpanded.Core','Vanilla Expanded Framework',2)
}
function Get-ContentIds($doc, $path) {
    if ($path -match '\\Defs\\') {
        foreach ($node in $doc.SelectNodes('/Defs/*/defName')) { 'Def/' + $node.InnerText }
    } elseif ($path -match '\\Languages\\(English|Japanese)\\(?:Keyed|DefInjected)\\') {
        $lang = $Matches[1]
        foreach ($node in $doc.SelectNodes('/LanguageData/*')) { "$lang/" + $node.LocalName }
    }
}
foreach ($mod in 'Inheritance.Core','Inheritance.World','Inheritance.Colony') {
    foreach ($existing in Get-ChildItem -LiteralPath "$OutputRoot\$mod" -File -Recurse -Filter '*.xml') {
        if ($targets.ContainsKey($existing.FullName)) { continue }
        foreach ($id in Get-ContentIds (Read-StagedXml $existing.FullName) $existing.FullName) { $used[$id]=$existing.Name }
    }
}
foreach ($path in $targets.Values) {
    $doc = Read-StagedXml $path
    if ($doc.OuterXml -match 'Anomaly|アノマリー|[简汉语这们过还两龙门继铁树环归锻战术遗传开闭让坟]') { throw "Unexpected content in $path" }
    if ($path -match '\\Inheritance\.(Core|World)\\Compat\\(\w+)\\Patches\\INH_\2\.xml$') {
        $module = $Matches[1]
        $folder = $Matches[2]
        $key = "$module/$folder"
        if (!$compat.ContainsKey($key)) { throw "Unexpected patch $path" }
        $id,$title,$count = $compat[$key]
        $load = Read-StagedXml "$OutputRoot\Inheritance.$module\LoadFolders.xml"
        $guard = $doc.SelectNodes("/Patch/Operation[@Class='PatchOperationFindMod' and @MayRequire='$id' and mods/li='$title' and count(mods/li)=1]")
        $ops = $doc.SelectNodes("/Patch/Operation/match[@Class='PatchOperationSequence']/operations/li")
        if (!$load.SelectSingleNode("/loadFolders/v1.7/li[@IfModActive='$id' and .='Compat/$folder']") -or
            $guard.Count -ne 1 -or $doc.SelectNodes('/Patch/*').Count -ne 1 -or $ops.Count -ne $count) { throw "Invalid package guard $path" }
        foreach ($op in $ops) {
            if ($op.Class -cne 'PatchOperationConditional' -or $op.nomatch -or $op.match.Class -cne 'PatchOperationAdd' -or
                $op.xpath -cne $op.match.xpath -or $op.xpath -notmatch 'not\(' -or !$op.match.value) { throw "Unsafe fallback $path" }
            [void][System.Xml.XPath.XPathExpression]::Compile($op.xpath)
        }
        $compat.Remove($key)
    } elseif ($path -ceq (Join-Path $source 'Inheritance.World\Patches\INH_11B_Endings.xml')) {
        $target = '/Defs/StorytellerDef/comps/li[incident="GiveQuest_EndGame_RoyalAscent"]'
        $op = $doc.SelectSingleNode("/Patch/Operation[@Class='PatchOperationConditional' and @MayRequire='Ludeon.RimWorld.Royalty']")
        if (!$op -or $doc.SelectNodes('/Patch/*').Count -ne 1 -or $op.SelectNodes('*').Count -ne 2 -or
            $op.xpath -cne $target -or $op.match.Class -cne 'PatchOperationRemove' -or
            $op.match.xpath -cne $target -or $op.SelectNodes('match/*').Count -ne 1) {
            throw "Unexpected ending patch $path"
        }
        [void][System.Xml.XPath.XPathExpression]::Compile($target)
    } elseif ($path -ceq (Join-Path $source 'Inheritance.World\Patches\INH_PhysicalCityVisit11.xml')) {
        $xp = 'Defs/WorldObjectDef[defName="Caravan"]'
        $first = $doc.SelectSingleNode('/Patch/Operation[1][@Class="PatchOperationConditional"]')
        $second = $doc.SelectSingleNode('/Patch/Operation[2][@Class="PatchOperationAdd"]')
        if ($doc.SelectNodes('/Patch/*').Count -ne 2 -or !$first -or !$second -or
            $first.xpath -cne ($xp + '/comps') -or $second.xpath -cne ($xp + '/comps') -or
            $first.SelectNodes('*').Count -ne 2 -or $first.nomatch.Class -cne 'PatchOperationAdd' -or
            $first.nomatch.xpath -cne $xp -or $first.nomatch.SelectNodes('*').Count -ne 2 -or
            $first.nomatch.SelectNodes('value/*').Count -ne 1 -or !$first.SelectSingleNode('nomatch/value/comps[not(*)]') -or
            $second.SelectNodes('*').Count -ne 2 -or $second.SelectNodes('value/*').Count -ne 1 -or
            !$second.SelectSingleNode('value/li[@Class="Inheritance.World.PhysicalCityCompProperties11" and not(*)]')) {
            throw "Unexpected caravan patch $path"
        }
    } elseif ($path -match '\\Inheritance\.World\\Patches\\INH_SeedTerritories_Surface\.xml$') {
        $op = $doc.SelectSingleNode('/Patch/Operation[@Class="PatchOperationAdd"]')
        if (!$op -or $doc.SelectNodes('/Patch/*').Count -ne 1 -or $op.SelectNodes('value/*').Count -ne 1 -or
            $op.xpath -cne '/Defs/PlanetLayerDef[defName="Surface"]/worldGenSteps[not(li="INH_SeedTerritories")]' -or
            $op.value.li -cne 'INH_SeedTerritories') { throw "Invalid Surface registration" }
    } elseif ($path -match '\\Inheritance\.World\\Patches\\Patch_RemoveVanillaFactionsAndReplaceSwarm\.xml$') {
        $groups = $doc.SelectNodes('/Patch/Operation')
        if ($groups.Count -ne 5 -or !$doc.SelectSingleNode("/Patch/Operation[@Class='PatchOperationSequence' and not(@MayRequire)]")) { throw "Invalid faction patch structure: $path" }
        foreach ($dlc in 'Royalty','Ideology','Biotech','Odyssey') {
            if (!$doc.SelectSingleNode("/Patch/Operation[@Class='PatchOperationFindMod' and @MayRequire='Ludeon.RimWorld.$dlc' and mods/li='$dlc']/match[@Class='PatchOperationSequence']")) { throw "Missing guard for $dlc" }
        }
        if ($doc.SelectSingleNode("//operations/li[not(@Class='PatchOperationConditional') or not(xpath=match/xpath) or not(match[@Class='PatchOperationRemove' or @Class='PatchOperationAdd' or @Class='PatchOperationReplace'])]")) { throw "Unexpected operation: $path" }
        if (!$doc.SelectSingleNode("//value/worldGenStep[@Class='Inheritance.World.WorldGenStep_SixNationRoster']")) { throw "Missing roster step" }
    } elseif ($path -match '\\Inheritance\.World\\Patches\\INH_CityRankIcons\.xml$') {
        $ops = $doc.SelectNodes('/Patch/Operation[@Class="PatchOperationAdd"]')
        $selector = '/Defs/WorldObjectDef[@ParentName="INH_WorldObjectBase" and starts-with(defName,"INH_City_")'
        if ($doc.SelectNodes('/Patch/*').Count -ne 2 -or $ops.Count -ne 2 -or
            $ops[0].xpath -cne ($selector + ' and not(worldObjectClass)]') -or
            $ops[1].xpath -cne ($selector + ' and contains(defName,"_Tier4") and not(expandingIconDrawSize)]') -or
            $ops[0].SelectSingleNode('value').OuterXml -cne '<value><worldObjectClass>Inheritance.World.RimWorld17RankedSettlement</worldObjectClass></value>' -or
            $ops[1].SelectSingleNode('value').OuterXml -cne '<value><expandingIconDrawSize>1.25</expandingIconDrawSize></value>') {
            throw "Invalid city icon patch"
        }
    } elseif ($path -match '\\Patches\\') {
        $ops = $doc.SelectNodes('/Patch/Operation')
        if ($ops.Count -ne 4) { throw "Expected four hub patches in $path" }
        foreach ($dlc in 'Royalty','Ideology','Biotech','Odyssey') {
            $guard = "Ludeon.RimWorld.$dlc"
            $op = $doc.SelectSingleNode("/Patch/Operation[@Class='PatchOperationAdd' and @MayRequire='$guard']")
            if (!$op -or !$op.SelectSingleNode("value/modExtensions[@MayRequire='$guard']/li[@Class='Inheritance.World.CulturalHubHint' and key='INH_HubHint_$dlc']")) {
                throw "Invalid hub patch for $dlc"
            }
            $target = @{ Royalty='Core/CultureTitles'; Ideology='Core/CultureIdeology'; Biotech='Core/Xenotypes_16'; Odyssey='World/OdysseyRelays' }[$dlc].Split('/')
            $defsXml = Read-StagedXml "$OutputRoot\Inheritance.$($target[0])\Defs\Inheritance_17\$($target[1]).xml"
            $hits = $defsXml.SelectNodes($op.xpath)
            if ($hits.Count -ne 6 -or @($hits | Where-Object { $_.MayRequire -cne $guard }).Count) { throw "Unexpected $dlc targets" }
        }
    }
    foreach ($id in Get-ContentIds $doc $path) {
        if ($used.ContainsKey($id)) { throw "Collision $id in $path and $($used[$id])" }
        $used[$id] = $path
    }
    foreach ($node in $doc.SelectNodes('/Defs/*')) {
        if ($node.LocalName -ceq 'WorldGenStepDef') {
            if ($path -notmatch '\\Inheritance\.World\\Defs\\WorldGenStepDefs\\INH_SeedTerritories\.xml$' -or
                $node.defName -cne 'INH_SeedTerritories' -or $node.order -cne '550' -or
                $node.worldGenStep.Class -cne 'Inheritance.World.WorldGenStep_InheritanceSphereTerritories') {
                throw "Invalid territory step"
            }
        } elseif ($node.LocalName -notin 'IncidentDef','HediffDef','PawnKindDef','ThingDef','ThoughtDef','TaleDef','RulePackDef','BackstoryDef','ScenarioDef') { throw "Unreviewed type in $path" }
        if ($path -match '\\Defs\\Literature\\') {
            $guard = switch -Regex ($node.defName) {
                '^INH_IdeoVoices_' { 'Ludeon.RimWorld.Ideology' }
                '^INH_619a_Office_' { 'Ludeon.RimWorld.Royalty' }
                '^INH_OrbitalArchives48_Orbital_' { 'Ludeon.RimWorld.Odyssey' }
                default { '' }
            }
            if ($node.GetAttribute('MayRequire') -cne $guard) { throw "Wrong DLC guard for $($node.defName)" }
        }
        if ($node.LocalName -eq 'ScenarioDef') {
            if ($challenges -cnotcontains $node.defName) { throw "Unexpected scenario in $path" }
            $guard = if ($node.defName -ceq 'INH_Challenge04_OrbitalRuinHunters_750a') { 'Ludeon.RimWorld.Odyssey' } else { '' }
            if ($node.GetAttribute('MayRequire') -cne $guard) { throw "Wrong DLC guard for $($node.defName)" }
        }
        $defs[$node.defName] = $node.LocalName
    }
    if ($path -match '\\Languages\\(English|Japanese)\\Keyed\\') {
        $lang = $Matches[1]
        foreach ($node in $doc.SelectNodes('/LanguageData/*')) {
            if ([string]::IsNullOrWhiteSpace($node.InnerText)) { throw "Empty string in $path" }
            $keys[$lang][$node.LocalName] = (@([regex]::Matches($node.InnerText,'\{[0-9]+\}') | ForEach-Object Value | Sort-Object) -join ',')
        }
    }
}
# 611a uses 180 injected fields per language, outside the Keyed inventory.
if (@($challenges | Where-Object { $defs[$_] -cne 'ScenarioDef' }).Count -or $compat.Count -or $keys.English.Count -ne 3853 -or $keys.Japanese.Count -ne 3853 -or $defs.Count -ne 397 -or $files.Count -ne 122 -or $defs['INH_Hediff_SwarmLink'] -ne 'HediffDef') {
    throw "Unexpected inventory: EN=$($keys.English.Count) JA=$($keys.Japanese.Count) Defs=$($defs.Count) files=$($files.Count)"
}
foreach ($key in $keys.English.Keys) {
    if (!$keys.Japanese.ContainsKey($key) -or $keys.English[$key] -cne $keys.Japanese[$key]) { throw "Key or placeholder mismatch: $key" }
}
foreach ($path in $targets.Values) {
    if ($path -match '\\DefInjected\\(\w+)\\') {
        $type = $Matches[1]
        foreach ($node in (Read-StagedXml $path).SelectNodes('/LanguageData/*')) {
            if ($type -ceq 'MainButtonDef' -and $node.LocalName -cin 'INH_SphereDashboard.label','INH_SphereDashboard.description') {
                $main = Read-StagedXml "$OutputRoot\Inheritance.World\Patches\MainTab.xml"
                $field = $node.LocalName.Split('.')[1]
                if ($main.SelectNodes("//MainButtonDef[defName='INH_SphereDashboard' and tabWindowClass='Inheritance.World.RimWorld17MainTabBridge']/$field").Count -ne 1) {
                    throw "Missing dashboard field $field"
                }
                continue
            }
            if ($defs[$node.LocalName.Split('.')[0]] -cne $type) { throw "Unknown target in $path" }
        }
    }
}
foreach ($path in $targets.Keys) {
    New-Item -ItemType Directory -Force -Path (Split-Path $path -Parent) | Out-Null
    Copy-Item -LiteralPath $targets[$path] -Destination $path -Force
}
Write-Host "REVIEWED_XML_OK files=$($files.Count) defs=$($defs.Count) keysPerLanguage=$($keys.English.Count)"
