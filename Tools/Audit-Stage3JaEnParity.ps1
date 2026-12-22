[CmdletBinding()]
param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\Stage3TextChecks.ps1"
$root=Split-Path $PSScriptRoot
$out="$root\work\stage3-lore-i18n-1219"
if ($OutputDirectory) { $out=$OutputDirectory }
New-Item -ItemType Directory -Force $out | Out-Null
$stage="$root\work\staging-mods-175036"
$report=@('# Stage 3 日英監査','','|対象|全XML|英Keyed|日Keyed|英のみ|日のみ|引数差|重複|空欄|未承認漢字・禁止語等|','|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|')
$issues=New-Object 'Collections.Generic.List[string]'
$reviewed=@{}
foreach ($scope in 'ReviewedContent','Staging') {
    $all=@{English=@{}; Japanese=@{}}
    $injected=@{}
    $defs=@{}
    $files=0
    $missingJa=$missingEn=$slots=$dupes=$empty=$bad=0
    foreach ($mod in 'Inheritance.Core','Inheritance.World','Inheritance.Colony') {
        $path=if($scope -eq 'Staging'){"$stage\$mod"}else{"$PSScriptRoot\ReviewedContent\$mod"}
        if ($scope -eq 'Staging' -and !(Test-Path "$path\Languages")) {throw "Missing $mod languages"}
        if (!(Test-Path $path)) {
            if($scope -eq 'Staging'){throw "Missing $path"}
            continue
        }
        foreach($f in Get-ChildItem -LiteralPath $path -File -Filter '*.xml' -Recurse) {
            $files++
            $doc=Read-StagedXml $f.FullName
            try {Test-Stage3Text ($f.Name + $doc.OuterXml + $doc.InnerText) $f.FullName}
            catch {$bad++; $issues.Add($_.Exception.Message)}
            foreach ($def in $doc.SelectNodes('/Defs/*/defName')) {
                $id=$def.InnerText
                if ($defs.ContainsKey($id)) {$dupes++; $issues.Add("Duplicate Def $id in $f")}
                $defs[$id]=$def.ParentNode.Name
            }
            if ($f.FullName -match '\\Languages\\(English|Japanese)\\DefInjected\\(\w+)\\') {
                $lang=$Matches[1]
                $type=$Matches[2]
                foreach ($node in $doc.SelectNodes('/LanguageData/*')) {
                    $id="$lang/$type/"+$node.Name
                    if ($injected.ContainsKey($id)) {$dupes++; $issues.Add("Duplicate injection $id in $f")}
                    if ([string]::IsNullOrWhiteSpace($node.InnerText)) {$empty++; $issues.Add("Empty $id in $f")}
                    $injected[$id]=$node.InnerXml
                }
            }
            if($f.FullName -notmatch '\\Languages\\(English|Japanese)\\Keyed\\'){continue}
            $lang=$Matches[1]
            if ($doc.DocumentElement.Name -cne 'LanguageData') {throw "Wrong root $f"}
            foreach ($node in $doc.SelectNodes('/LanguageData/*')) {
                $k=$node.Name
                $v=$node.InnerText
                if ($all[$lang].ContainsKey($k)) {$dupes++; $issues.Add("Duplicate $lang $k in $f")}
                if ([string]::IsNullOrWhiteSpace($v)) {$empty++;$issues.Add("Empty $lang $k in $f")}
                $all[$lang][$k]=@{name=$k; value=$v; mod=$mod; tokens=(Get-Stage3Slots $v)}
            }
        }
    }
    foreach ($id in $injected.Keys) {
        if ($id -cmatch '^English/BackstoryDef/INH_Backstory_' -and !$injected.ContainsKey($id.Replace('English/','Japanese/'))) {
            $issues.Add("Missing Japanese backstory $id")
        }
    }
    Write-Host "$scope defs=$($defs.Count) injectedFields=$($injected.Count)"
    foreach($k in $all.English.Keys) {
        $en=$all.English[$k]
        $ja=$all.Japanese[$k]
        if (!$ja -or $en.name -cne $ja.name -or $en.mod -cne $ja.mod) {$missingJa++; $issues.Add("JA missing/misplaced $k")}
        elseif($en.tokens -cne $ja.tokens) {$slots++; $issues.Add("$k EN=$($en.tokens) JA=$($ja.tokens)")}
    }
    foreach($k in $all.Japanese.Keys) {if(!$all.English.ContainsKey($k)){$missingEn++; $issues.Add("EN missing $k")}}
    foreach($lang in 'English','Japanese'){
        $lore=@($all[$lang].Keys | Where-Object {$_ -clike 'INH_Lore300_*'})
        if($lore.Count -ne 300){$issues.Add("$scope $lang lore=$($lore.Count)")}
        foreach ($cat in 'Flavor','City','Trade','Diplo','Lira','Craft') {
            foreach($i in 1..50) {
                $k='INH_Lore300_{0}_{1:000}' -f $cat,$i
                if ($all[$lang][$k].name -cne $k -or $all[$lang][$k].mod -ne 'Inheritance.World') {$issues.Add("Missing $k $lang")}
            }
        }
        if($scope -eq 'ReviewedContent'){$reviewed[$lang]=$all[$lang]}
        else {
            foreach($k in $reviewed[$lang].Keys) {
                if ($all[$lang][$k].value -cne $reviewed[$lang][$k].value){$issues.Add("Staging drift $lang $k")}
            }
        }
    }
    $report+="|$scope|$files|$($all.English.Count)|$($all.Japanese.Count)|$missingJa|$missingEn|$slots|$dupes|$empty|$bad|"
}
$report+=@('','ReviewedContent とステージの全XMLを文字検査。Def名とDefInjectedの重複、注入の空欄、英語来歴の日本語対応を検査。Keyed は所属、キーの大文字小文字、波括弧内の引数と出現回数を照合。日英各300件の連番および校閲元とステージの文面も検査。','',
"System.Xml で DTD 禁止、外部解決なし。簡体字検査は日本語として確認済みの漢字 $($kanji.Length) 字の許可表を使用。日中共通字は日本語として許可。対象外 DLC 語、文字化けの検査式は Stage3TextChecks.ps1 を参照。",'')
if($issues.Count){$report+='FAIL';$report+=$issues.ToArray()}else{$report+='PASS　片側欠落・引数差・簡体字・対象外 DLC 語はいずれも 0。'}
[IO.File]::WriteAllLines("$out\JaEnParityZeroReport.md",[string[]]$report)
$report
if($issues.Count){throw "$($issues.Count) audit failures"}
