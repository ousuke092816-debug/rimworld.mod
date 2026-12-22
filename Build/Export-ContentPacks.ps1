param([string]$OutputDir = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\generated-packs-175033'))
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$workRoot = Join-Path $root 'work'
if ((Test-Path -LiteralPath $workRoot) -and ((Get-Item -LiteralPath $workRoot -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Work directory cannot be a reparse point' }
$allowed = [IO.Path]::GetFullPath((Join-Path $root 'work\generated-packs-175033')).TrimEnd('\')
$destination = [IO.Path]::GetFullPath($OutputDir).TrimEnd('\')
if (-not [string]::Equals($destination, $allowed, [StringComparison]::OrdinalIgnoreCase)) { throw "OutputDir must be $allowed" }
if (Test-Path -LiteralPath $destination) {
    if ((Get-Item -LiteralPath $destination -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'OutputDir cannot be a reparse point' }
}
$destination = Join-Path $destination 'batch129b-verified'
if ((Test-Path -LiteralPath $destination) -and ((Get-Item -LiteralPath $destination -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Batch output cannot be a reparse point' }
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$runner = [IO.File]::ReadAllText((Join-Path $root 'Build\Run-PureTests.ps1'))
# Runtime adapters require game assemblies and are not dependencies of the offline exporters.
$paths = [regex]::Matches($runner, "'((?:Source\\)[^']+\.cs)'") | ForEach-Object { $_.Groups[1].Value } | Where-Object { [IO.Path]::GetFileName($_) -notlike 'RimWorld17*' } | ForEach-Object { Join-Path $root $_ }
$paths += Join-Path $root 'Source\World\RimWorld17PatchOperationsExporter.cs'
$paths += Join-Path $root 'Source\Core\RimWorld17DefCrossReferenceValidator.cs'
$paths += Join-Path $root 'Source\Core\CultureHairAndBeardStyleXmlExporter.cs'
$paths += Join-Path $root 'Source\World\CultureTraderKindXmlExporter.cs'
$paths += Join-Path $root 'Source\World\GrandMasterReleaseAuditV4Model.cs'
$paths = @($paths | Select-Object -Unique)
$paths += Join-Path $root 'Source\World\FinalReleaseReadinessV2Model.cs' | Where-Object { $paths -notcontains $_ }
function Write-Artifact([string]$Relative, [byte[]]$Bytes) {
    $path = [IO.Path]::GetFullPath((Join-Path $destination $Relative.Replace('/', '\')))
    if (-not $path.StartsWith($destination + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Unsafe path: $Relative" }
    $parent = [IO.Path]::GetDirectoryName($path)
    $current = $destination
    foreach ($part in $parent.Substring($destination.Length).Trim('\').Split('\')) {
        if (-not $part) { continue }
        $current = Join-Path $current $part
        if (Test-Path -LiteralPath $current) {
            if ((Get-Item -LiteralPath $current -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Reparse point: $current" }
        } else { [void][IO.Directory]::CreateDirectory($current) }
    }
    if (Test-Path -LiteralPath $path) {
        $item = Get-Item -LiteralPath $path -Force
        if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Unsafe existing path: $path" }
        $old = [IO.File]::ReadAllBytes($path)
        if ($old.Length -ne $Bytes.Length -or [Convert]::ToBase64String($old) -cne [Convert]::ToBase64String($Bytes)) { throw "Existing artifact differs; preserved: $path" }
    } else { [IO.File]::WriteAllBytes($path, $Bytes) }
}
$assemblyPath = Join-Path $env:TEMP ('InheritancePlanner-' + [Guid]::NewGuid().ToString('N') + '.dll')
try {
    & $compiler /nologo /langversion:5 /optimize+ /target:library ("/out:$assemblyPath") /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll @paths
    if ($LASTEXITCODE -ne 0) { throw 'Planner compilation failed' }
    [void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($assemblyPath))
    $plan = [Inheritance.Core.ContentPackExportPlanner]::BuildFullPlan('0.4.17', '1.7')
    if (-not $plan.ValidationReport.Passed) { throw ($plan.ValidationReport.Violations -join '; ') }
    [void][IO.Directory]::CreateDirectory($destination)
    $utf8 = New-Object System.Text.UTF8Encoding($false, $true)
    $entries = @()
    $extra = @{}
    # Each generated content pack needs its own RimWorld load-folder declaration.
    # This is an offline snapshot; lint and readiness failures remain explicit.
    $loadFolders = [Inheritance.World.ReleasePackagingPlannerModel]::LoadFoldersXml()
    foreach ($pack in $plan.Packs) {
        $extra[$pack.PackId + '/LoadFolders.xml'] = $loadFolders
    }
    $extra['Research/Defs.xml'] = [Inheritance.Core.ResearchAndScenarioXmlExporter]::ExportResearchDefsXml()
    $extra['Research/Languages/English.xml'] = [Inheritance.Core.ResearchAndScenarioXmlExporter]::ExportResearchKeyedTranslationsXml($false)
    $extra['Research/Languages/Japanese.xml'] = [Inheritance.Core.ResearchAndScenarioXmlExporter]::ExportResearchKeyedTranslationsXml($true)
    $extra['Research/Scenarios.xml'] = [Inheritance.Core.ResearchAndScenarioXmlExporter]::ExportScenarioDefsXml()
    $extra['Research/ScenarioLanguages/English.xml'] = [Inheritance.Core.ResearchAndScenarioXmlExporter]::ExportScenarioKeyedTranslationsXml($false)
    $extra['Research/ScenarioLanguages/Japanese.xml'] = [Inheritance.Core.ResearchAndScenarioXmlExporter]::ExportScenarioKeyedTranslationsXml($true)
    $extra['Faction/Defs.xml'] = [Inheritance.World.FactionAndIncidentXmlExporter]::ExportDefsXml()
    $extra['Faction/Languages/English.xml'] = [Inheritance.World.FactionAndIncidentXmlExporter]::ExportKeyedTranslationsXml($false)
    $extra['Faction/Languages/Japanese.xml'] = [Inheritance.World.FactionAndIncidentXmlExporter]::ExportKeyedTranslationsXml($true)
    $extra['WorldObjects/Defs.xml'] = [Inheritance.World.WorldObjectAndSiteXmlExporter]::ExportDefsXml()
    $extra['WorldObjects/Languages/English.xml'] = [Inheritance.World.WorldObjectAndSiteXmlExporter]::ExportKeyedXml($false)
    $extra['WorldObjects/Languages/Japanese.xml'] = [Inheritance.World.WorldObjectAndSiteXmlExporter]::ExportKeyedXml($true)
    $extra['CultureCatalogue/Recipes.xml'] = [Inheritance.Core.CultureThingAndRecipeXmlExporter]::ExportRecipeDefsXml()
    $extra['CultureCatalogue/Languages/English.xml'] = [Inheritance.Core.CultureThingAndRecipeXmlExporter]::ExportKeyedTranslationsXml($false)
    $extra['CultureCatalogue/Languages/Japanese.xml'] = [Inheritance.Core.CultureThingAndRecipeXmlExporter]::ExportKeyedTranslationsXml($true)
    $species = [Inheritance.Core.SpeciesAppearanceManifestExporter]::CreateStandardManifest()
    $modules = [Inheritance.Core.InheritanceModuleGraph]::CreateStandardManifest()
    $extra['Appearance/Manifest.xml'] = [Inheritance.Core.SpeciesAppearanceManifestExporter]::ExportManifestXml($species, $modules)
    $extra['Appearance/Defs.xml'] = [Inheritance.Core.SpeciesAppearanceManifestExporter]::ExportAlienRaceDefsXml($species, $modules)
    $extra['Appearance/Languages/English.xml'] = [Inheritance.Core.SpeciesAppearanceManifestExporter]::ExportKeyedXml($species, $modules, $false)
    $extra['Appearance/Languages/Japanese.xml'] = [Inheritance.Core.SpeciesAppearanceManifestExporter]::ExportKeyedXml($species, $modules, $true)
    $extra['Ideology/Defs.xml'] = [Inheritance.Core.CultureIdeologyXmlExporter]::ExportDefsXml()
    $extra['Ideology/Keyed/English.xml'] = [Inheritance.Core.CultureIdeologyXmlExporter]::ExportKeyedXml($false)
    $extra['Ideology/Keyed/Japanese.xml'] = [Inheritance.Core.CultureIdeologyXmlExporter]::ExportKeyedXml($true)
    $extra['Ideology/MemeDefInjected/English.xml'] = [Inheritance.Core.CultureIdeologyXmlExporter]::ExportDefInjectedXml($false, $true)
    $extra['Ideology/MemeDefInjected/Japanese.xml'] = [Inheritance.Core.CultureIdeologyXmlExporter]::ExportDefInjectedXml($true, $true)
    $extra['Ideology/PreceptDefInjected/English.xml'] = [Inheritance.Core.CultureIdeologyXmlExporter]::ExportDefInjectedXml($false, $false)
    $extra['Ideology/PreceptDefInjected/Japanese.xml'] = [Inheritance.Core.CultureIdeologyXmlExporter]::ExportDefInjectedXml($true, $false)
    $extra['Royalty/Defs.xml'] = [Inheritance.Core.CultureTitleXmlExporter]::ExportRoyalTitleDefs()
    $extra['Royalty/Languages/English.xml'] = [Inheritance.Core.CultureTitleXmlExporter]::ExportKeyed($false)
    $extra['Royalty/Languages/Japanese.xml'] = [Inheritance.Core.CultureTitleXmlExporter]::ExportKeyed($true)
    $lore = [Inheritance.Core.RichLoreLocalizationModel]::CreateStandard()
    $extra['RichLore/Keyed/English.xml'] = $lore.EnglishXml
    $extra['RichLore/Keyed/Japanese.xml'] = $lore.JapaneseXml
    $extra['Diplomacy/Keyed/English.xml'] = [Inheritance.World.DiplomacyAndEventTextBankModel]::ExportKeyedXml($false)
    $extra['Diplomacy/Keyed/Japanese.xml'] = [Inheritance.World.DiplomacyAndEventTextBankModel]::ExportKeyedXml($true)
    $extra['Patches/MainTab.xml'] = [Inheritance.World.RimWorld17PatchOperationsExporter]::ExportMainTabPatch()
    $extra['Patches/IdeologyStyles.xml'] = [Inheritance.Core.CultureHairAndBeardStyleXmlExporter]::ExportMemePatchesXml($true)
    $extra['Patches/CultureTraders.xml'] = [Inheritance.World.CultureTraderKindXmlExporter]::ExportFactionPatchesXml()
    $extra['Style/Defs.xml'] = [Inheritance.Core.CultureHairAndBeardStyleXmlExporter]::ExportDefsXml($true)
    $extra['Style/Languages/English.xml'] = [Inheritance.Core.CultureHairAndBeardStyleXmlExporter]::ExportDefInjectedXml($true, $false)
    $extra['Style/Languages/Japanese.xml'] = [Inheritance.Core.CultureHairAndBeardStyleXmlExporter]::ExportDefInjectedXml($true, $true)
    $extra['Traders/Defs.xml'] = [Inheritance.World.CultureTraderKindXmlExporter]::ExportDefsXml()
    $extra['Traders/Languages/English.xml'] = [Inheritance.World.CultureTraderKindXmlExporter]::ExportDefInjectedXml($false)
    $extra['Traders/Languages/Japanese.xml'] = [Inheritance.World.CultureTraderKindXmlExporter]::ExportDefInjectedXml($true)
    $extra['ArtTale/Defs.xml'] = [Inheritance.Core.CultureArtAndTaleXmlExporter]::ExportDefsXml()
    $extra['ArtTale/Languages/English.xml'] = [Inheritance.Core.CultureArtAndTaleXmlExporter]::ExportKeyedXml($false)
    $extra['ArtTale/Languages/Japanese.xml'] = [Inheritance.Core.CultureArtAndTaleXmlExporter]::ExportKeyedXml($true)
    [Inheritance.Core.CultureArtAndTaleXmlExporter]::ValidateExport($extra['ArtTale/Defs.xml'], $extra['ArtTale/Languages/English.xml'], $extra['ArtTale/Languages/Japanese.xml'])
    $extra['Quests/Defs.xml'] = [Inheritance.World.CulturalQuestCatalogExporter]::ExportQuestScriptDefs()
    $extra['Quests/Languages/English.xml'] = [Inheritance.World.CulturalQuestCatalogExporter]::ExportKeyedXml('en')
    $extra['Quests/Languages/Japanese.xml'] = [Inheritance.World.CulturalQuestCatalogExporter]::ExportKeyedXml('ja')
    $extra['SwarmResearch/Defs.xml'] = [Inheritance.World.SwarmCountermeasureResearchModel]::ExportResearchDefsXml()
    $extra['SwarmResearch/Languages/English.xml'] = [Inheritance.World.SwarmCountermeasureResearchModel]::ExportKeyedXml($false)
    $extra['SwarmResearch/Languages/Japanese.xml'] = [Inheritance.World.SwarmCountermeasureResearchModel]::ExportKeyedXml($true)
    $extra['Thoughts/Defs.xml'] = [Inheritance.Core.CultureThoughtAndMoodXmlExporter]::ExportDefsXml()
    $extra['Thoughts/Languages/English.xml'] = [Inheritance.Core.CultureThoughtAndMoodXmlExporter]::ExportDefInjectedXml($false)
    $extra['Thoughts/Languages/Japanese.xml'] = [Inheritance.Core.CultureThoughtAndMoodXmlExporter]::ExportDefInjectedXml($true)
    $extra['Hediffs/Defs.xml'] = [Inheritance.Core.CultureHediffAndBionicXmlExporter]::ExportDefsXml()
    $extra['Hediffs/Languages/English.xml'] = [Inheritance.Core.CultureHediffAndBionicXmlExporter]::ExportDefInjectedXml($false)
    $extra['Hediffs/Languages/Japanese.xml'] = [Inheritance.Core.CultureHediffAndBionicXmlExporter]::ExportDefInjectedXml($true)
    $extra['Backstories/Defs.xml'] = [Inheritance.Core.CultureBackstoryXmlExporter]::ExportDefsXml()
    $extra['Backstories/Languages/English.xml'] = [Inheritance.Core.CultureBackstoryXmlExporter]::ExportDefInjectedXml($false)
    $extra['Backstories/Languages/Japanese.xml'] = [Inheritance.Core.CultureBackstoryXmlExporter]::ExportDefInjectedXml($true)
    $extra['NeedAndJoy/Defs.xml'] = [Inheritance.Core.CultureNeedAndJoyXmlExporter]::ExportDefsXml()
    $extra['NeedAndJoy/JoyLanguages/English.xml'] = [Inheritance.Core.CultureNeedAndJoyXmlExporter]::ExportJoyKindDefInjectedXml($false)
    $extra['NeedAndJoy/JoyLanguages/Japanese.xml'] = [Inheritance.Core.CultureNeedAndJoyXmlExporter]::ExportJoyKindDefInjectedXml($true)
    $extra['NeedAndJoy/RoomRoleLanguages/English.xml'] = [Inheritance.Core.CultureNeedAndJoyXmlExporter]::ExportRoomRoleDefInjectedXml($false)
    $extra['NeedAndJoy/RoomRoleLanguages/Japanese.xml'] = [Inheritance.Core.CultureNeedAndJoyXmlExporter]::ExportRoomRoleDefInjectedXml($true)
    $extra['OdysseyRelays/Defs.xml'] = [Inheritance.World.OdysseyOrbitalSiteHookModel]::ExportWorldObjectDefsXml()
    foreach ($spec in [Inheritance.Core.SteamWorkshopPublishingPackModel]::CreateStandard()) {
        foreach ($lang in [Enum]::GetValues([Inheritance.Core.WorkshopLanguage])) {
            $bb = [Inheritance.Core.SteamWorkshopPublishingPackModel]::RenderDescription($spec, $lang)
            if (-not [Inheritance.Core.SteamWorkshopPublishingPackModel]::ValidateDescription($spec, $lang, $bb)) { throw "Workshop BBCode validation failed for $($spec.ModuleName)/$lang" }
            $extra[('SteamWorkshop/{0}.{1}.bbcode' -f $spec.ModuleName, $lang)] = $bb
        }
    }
    foreach ($kind in [Enum]::GetValues([Inheritance.Core.ReleaseDocKind])) {
        foreach ($language in [Enum]::GetValues([Inheritance.Core.ReleaseDocLanguage])) {
            $doc = [Inheritance.Core.ReleaseDocsGeneratorModel]::Generate($kind, $language)
            if (-not [Inheritance.Core.ReleaseDocsGeneratorModel]::Validate($doc, $kind, $language)) { throw 'Release document validation failed' }
            $extra[('ReleaseDocs/{0}.{1}.md' -f $kind, $language)] = $doc
        }
    }
    $patches = [string[]]@($extra['Patches/IdeologyStyles.xml'], $extra['Patches/CultureTraders.xml'])
    [Inheritance.World.RimWorld17PatchOperationsExporter]::ValidateXml($extra['Patches/MainTab.xml'])
    $grandAudit = [Inheritance.World.GrandSuiteAuditV3]::EvaluateAll($null, $null, $null, $patches, $null)
    $extra['grand-suite-audit-v3.xml'] = [Inheritance.World.GrandSuiteAuditV3XmlCodec]::Serialize($grandAudit)
    [void][Inheritance.World.GrandSuiteAuditV3XmlCodec]::Deserialize($extra['grand-suite-audit-v3.xml'])
    $report = [Inheritance.World.FullModPackLinter]::AuditStandard()
    if (-not $report.Passed) { throw ("Full mod pack lint failed: " + ($report.Violations -join '; ')) }
    $extra['full-lint-report.xml'] = [Inheritance.World.FullModPackLintXmlCodec]::Serialize($report)
    $crossRefDocs = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
    foreach ($file in $plan.AllFiles) {
        if ($file.RelativePath -match '/Defs/.*\.xml$') { $crossRefDocs[$file.RelativePath] = $file.Utf8Content }
    }
    foreach ($k in ($extra.Keys | Sort-Object)) {
        if ($k -match '(Defs|Scenarios|Recipes)\.xml$') { $crossRefDocs['Defs/' + $k] = $extra[$k] }
    }
    $crossRefReport = [Inheritance.Core.RimWorld17DefCrossReferenceValidator]::Audit($crossRefDocs)
    if (-not $crossRefReport.IsValid) {
        $errMsgs = @($crossRefReport.Errors | ForEach-Object { "$($_.Code)@$($_.Path)[$($_.DefName)]:$($_.Detail)" })
        throw ("Cross-reference audit failed ($($crossRefReport.Errors.Count) errors): " + ($errMsgs -join '; '))
    }
    $v4Input = New-Object Inheritance.World.GrandMasterReleaseAuditV4Inputs
    $v4Input.XmlDocuments = $crossRefDocs
    $v4Audit = [Inheritance.World.GrandMasterReleaseAuditV4]::EvaluateAll($v4Input)
    $extra['grand-master-audit-v4.xml'] = [Inheritance.World.GrandMasterReleaseAuditV4XmlCodec]::Serialize($v4Audit)
    [void][Inheritance.World.GrandMasterReleaseAuditV4XmlCodec]::Deserialize($extra['grand-master-audit-v4.xml'])
    foreach ($file in $plan.AllFiles) {
        $relative = $file.RelativePath.Replace('/', '\')
        $path = [IO.Path]::GetFullPath((Join-Path $destination $relative))
        if (-not $path.StartsWith($destination + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Unsafe path: $relative" }
        Write-Artifact $file.RelativePath ($utf8.GetBytes($file.Utf8Content))
        $entries += [ordered]@{ path = $file.RelativePath; sha256 = $file.Sha256; utf8ByteLength = $file.Utf8ByteLength }
    }
    foreach ($relative in ($extra.Keys | Sort-Object)) {
        $path = [IO.Path]::GetFullPath((Join-Path $destination $relative.Replace('/', '\')))
        if (-not $path.StartsWith($destination + '\', [StringComparison]::OrdinalIgnoreCase) -or @($entries | Where-Object { $_.path -ieq $relative }).Count -ne 0) { throw "Unsafe or duplicate path: $relative" }
        $bytes = $utf8.GetBytes($extra[$relative])
        Write-Artifact $relative $bytes
        $sha = [Security.Cryptography.SHA256]::Create()
        try { $hash = ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
        $entries += [ordered]@{ path = $relative; sha256 = $hash; utf8ByteLength = $bytes.Length }
    }
    # Compare the planned bytes to two fresh inventories of the immutable export.
    function Read-Payload {
        foreach ($item in Get-ChildItem -LiteralPath $destination -Recurse -Force -File -Filter '*.xml') {
            $name = $item.FullName.Substring($destination.Length + 1).Replace('\','/')
            if ($name -in 'grand-master-audit-v4.xml','grand-suite-audit-v3.xml','full-lint-report.xml','final-release-v2-audit.xml') { continue }
            [Inheritance.World.SafeModFile]::new($name,[IO.File]::ReadAllBytes($item.FullName),(Get-FileHash -LiteralPath $item.FullName).Hash.ToLowerInvariant())
        }
    }
    $payload = [Inheritance.World.SafeModFile[]]@(
        foreach ($file in $plan.AllFiles) {
            [Inheritance.World.SafeModFile]::new($file.RelativePath,$utf8.GetBytes($file.Utf8Content),$file.Sha256)
        }
        foreach ($name in $extra.Keys) {
            if ($name -like '*/*.xml') {
                $bytes = $utf8.GetBytes($extra[$name])
                $sha = [Security.Cryptography.SHA256]::Create()
                try { $hash = ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
                [Inheritance.World.SafeModFile]::new($name,$bytes,$hash)
            }
        }
    )
    $staging = [Inheritance.World.SafeModStagingDeployModel]::new($payload,[Inheritance.World.SafeModFile[]]@(Read-Payload),[string[]]$payload.Path,[string[]]@())
    $audit = [Inheritance.World.FinalReleaseReadinessV2Auditor]::EvaluateGeneratedXml($staging,[Inheritance.World.SafeModFile[]]@(Read-Payload))
    if (!$audit.OfflineReadinessPassed) { throw ($audit.Violations -join '; ') }
    $xml = [Inheritance.World.FinalReleaseReadinessV2XmlCodec]::Serialize($audit)
    [void][Inheritance.World.FinalReleaseReadinessV2XmlCodec]::Deserialize($xml)
    $auditName = 'final-release-v2-audit.xml'
    Write-Artifact $auditName $utf8.GetBytes($xml)
    $entries += [ordered]@{ path=$auditName; sha256=(Get-FileHash -LiteralPath (Join-Path $destination $auditName)).Hash.ToLowerInvariant(); utf8ByteLength=$utf8.GetByteCount($xml) }
    $oldManifest = Join-Path $destination 'manifest.sha256.json'
    if (Test-Path -LiteralPath $oldManifest) {
        $item = Get-Item -LiteralPath $oldManifest -Force
        if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unsafe existing manifest' }
        $oldBytes = [IO.File]::ReadAllBytes($oldManifest)
        $oldSha = [Security.Cryptography.SHA256]::Create()
        try { $oldHash = ([BitConverter]::ToString($oldSha.ComputeHash($oldBytes))).Replace('-', '').ToLowerInvariant() } finally { $oldSha.Dispose() }
        $entries += [ordered]@{ path = 'manifest.sha256.json'; sha256 = $oldHash; utf8ByteLength = $oldBytes.Length }
    }
    $manifest = [ordered]@{ planBundleDigest = $plan.ValidationReport.PlanBundleDigest; lintPassed = $report.Passed; crossRefErrorCount = $crossRefReport.Errors.Count; offlineReadinessPassed = $audit.OfflineReadinessPassed; files = $entries }
    $manifestName = 'manifest.batch129b.sha256.json'
    $manifestBytes = $utf8.GetBytes((ConvertTo-Json -InputObject $manifest -Depth 5))
    Write-Artifact $manifestName $manifestBytes
    $saved = Get-Content -LiteralPath (Join-Path $destination $manifestName) -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($saved.files.Count -ne $entries.Count -or $saved.planBundleDigest -ne $plan.ValidationReport.PlanBundleDigest) { throw 'Manifest mismatch' }
    foreach ($entry in $saved.files) {
        $path = Join-Path $destination ($entry.path.Replace('/', '\'))
        $bytes = [IO.File]::ReadAllBytes($path)
        $sha = [Security.Cryptography.SHA256]::Create()
        try { $hash = ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
        if ($hash -cne $entry.sha256 -or $bytes.Length -ne $entry.utf8ByteLength) { throw "Verification failed: $($entry.path)" }
        if ($entry.path.EndsWith('.xml', [StringComparison]::OrdinalIgnoreCase)) {
            $settings = New-Object System.Xml.XmlReaderSettings
            $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit; $settings.XmlResolver = $null
            $reader = [System.Xml.XmlReader]::Create($path, $settings)
            try { while ($reader.Read()) {} } finally { $reader.Dispose() }
        }
    }
    foreach ($artifact in $report.Artifacts) {
        $parts = $artifact.Split('|')
        $entry = @($saved.files | Where-Object { $_.path -ceq $parts[0] })
        if ($entry.Count -ne 1 -or $entry[0].sha256 -cne $parts[1]) { throw "Lint artifact mismatch: $artifact" }
    }
    $expectedPaths = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in $saved.files) { if (-not $expectedPaths.Add($entry.path.Replace('/', '\'))) { throw "Duplicate manifest path: $($entry.path)" } }
    [void]$expectedPaths.Add($manifestName)
    foreach ($diskFile in Get-ChildItem -LiteralPath $destination -Recurse -File -Force) {
        $relativeFile = $diskFile.FullName.Substring($destination.Length + 1)
        if (-not $expectedPaths.Remove($relativeFile)) { throw "Unlisted file: $relativeFile" }
    }
    if ($expectedPaths.Count -ne 0) { throw 'Manifest inventory is incomplete on disk' }
    $manifestHash = (Get-FileHash -LiteralPath (Join-Path $destination $manifestName) -Algorithm SHA256).Hash.ToLowerInvariant()
    Write-Host "Verified $($saved.files.Count) files; manifest SHA-256: $manifestHash; lint passed: $($report.Passed); offline readiness: $($audit.OfflineReadinessPassed); violations: $($audit.Violations.Count)"
} finally { if (Test-Path -LiteralPath $assemblyPath) { Remove-Item -LiteralPath $assemblyPath -Force } }
