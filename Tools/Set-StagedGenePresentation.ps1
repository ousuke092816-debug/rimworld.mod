# A short label fits the xenotype editor. The full trait name remains in the description.
# Keep IDs, gameplay stats, eligibility, prerequisites and save references untouched.
function Set-GenePresentation([xml]$doc, [string]$coreRoot) {
    $effects = @{
        Eye='EmberVision CanopySense HeatSense RootSense SporeSense FarSight HorizonVision MotionSenses StoneSense CurrentSense EstuarySense KeenSenses ThreatAwareness'
        Ear='FaultHearing DriftHearing SignalDiscrimination'
        Fire='ForgeCycle FurnaceFrame HeatMetabolism ThermalReserve TemperedFrame'
        Ice='ColdEndurance FrostFrame SnowFrame TundraCycle WinterReserve'
        Leaf='BarkFrame CompostCycle LivingFiber PlantMetabolism SymbioticSkin'
        Water='AmphibiousBalance Osmoregulation ReefFrame SaltMembrane TideFrame WaterReserve'
        Food='NutrientCycle LowMetabolism'
        Feather='AirflowCycle GliderFrame HighAltitude LightFrame WindFrame'
        Strength='HeavyFrame MiningStrength HeavyRepair GuardReflex ShockBracing'
        Travel='WayfinderCraft CoastalMobility TrailCraft ExpeditionCraft FieldAdaptation TerrainHandling'
        Health='AgrarianRecovery PurifierCycle RecoveryReserve'
        Aim='RangedAim PrecisionControl'
        Craft='PrecisionCraft SmithGrip CultivatorGrip RestorationCraft ClimberGrip FortressCraft MasonryGrip ReefCraft SailorGrip SentinelGrip'
        Mind='HeatFocus SeismicFocus SnowFocus ArchiveSense DeepRecall PatternRecognition TeamCoordination'
        Energy='OxygenReserve CrystalCycle MineralReserve EnduranceCycle EnergyRegulation ExpeditionReserve ReserveCycle'
        Shield='BastionFrame MineralSkin StrataFrame HornedFurFrame AegisFrame ImpactDamping SiegeStability VanguardArmor'
    }
    $byKey = @{}
    foreach ($icon in $effects.Keys) {
        foreach ($key in $effects[$icon].Split(' ')) {
            if ($byKey.ContainsKey($key)) { throw "Multiple gene symbols for $key" }
            $byKey[$key] = $icon
        }
    }
    $short = @{
        EmberVision='Ember sight'; ForgeCycle='Forge cycle'; FurnaceFrame='Furnace'; HeatFocus='Heat focus'
        HeatMetabolism='Heat burn'; HeatSense='Heat sense'; HeavyFrame='Heavy build'; MiningStrength='Deep mining'
        PrecisionCraft='Fine craft'; SmithGrip='Smith grip'; TemperedFrame='Tempering'; ThermalReserve='Heat store'
        AgrarianRecovery='Regrowth'; BarkFrame='Bark frame'; CanopySense='Canopy'; CompostCycle='Compost'
        CultivatorGrip='Farm grip'; LivingFiber='Live fiber'; NutrientCycle='Nutrition'; PlantMetabolism='Plant fuel'
        RestorationCraft='Restoration'; RootSense='Root sense'; SporeSense='Spore sense'; SymbioticSkin='Symbiosis'
        AirflowCycle='Airflow'; ClimberGrip='Climb grip'; FarSight='Far sight'; GliderFrame='Gliding'
        HighAltitude='Thin air'; HorizonVision='Horizon'; LightFrame='Light build'; MotionSenses='Motion'
        OxygenReserve='Air store'; RangedAim='Long aim'; WayfinderCraft='Wayfinding'; WindFrame='Wind frame'
        BastionFrame='Bastion'; CrystalCycle='Crystals'; FaultHearing='Fault ear'; FortressCraft='Fortification'
        HeavyRepair='Heavy repair'; LowMetabolism='Slow burn'; MasonryGrip='Mason grip'; MineralReserve='Ore store'
        MineralSkin='Stone skin'; SeismicFocus='Quake focus'; StoneSense='Stone sense'; StrataFrame='Strata'
        AmphibiousBalance='Amphibious'; CoastalMobility='Coastal gait'; CurrentSense='Currents'; EstuarySense='Estuary'
        Osmoregulation='Osmosis'; PurifierCycle='Purification'; ReefCraft='Reef craft'; ReefFrame='Reef frame'
        SailorGrip='Sailor grip'; SaltMembrane='Salt skin'; TideFrame='Tide frame'; WaterReserve='Water store'
        ColdEndurance='Cold hardy'; DriftHearing='Snow ear'; FrostFrame='Frost frame'; GuardReflex='Guard reflex'
        HornedFurFrame='Horned fur'; KeenSenses='Keen senses'; SentinelGrip='Guard grip'; SnowFocus='Snow focus'
        SnowFrame='Snow frame'; TrailCraft='Trailcraft'; TundraCycle='Tundra'; WinterReserve='Winter fuel'
        AegisFrame='aegis'; ArchiveSense='lore'; DeepRecall='recall'; EnduranceCycle='stamina'; EnergyRegulation='energy'
        ExpeditionCraft='trek'; ExpeditionReserve='stores'; FieldAdaptation='field'; ImpactDamping='buffer'; PatternRecognition='pattern'
        PrecisionControl='control'; RecoveryReserve='healing'; ReserveCycle='reserve'; ShockBracing='brace'; SiegeStability='siege'
        SignalDiscrimination='signal'; TeamCoordination='team'; TerrainHandling='terrain'; ThreatAwareness='alert'; VanguardArmor='armor'
    }
    $prefix = @{Starmound='Star'; Irontree='Iron'; Forge='Forge'; Whitecrown='Crown'; Tidering='Tide'; Skymark='Sky'}
    $fallback = @{INH_BodyFrame='BodyHulk'; INH_Sensory='Darkvision'; INH_Metabolism='ArchiteMetabolism'; INH_LaborAndCombat='ElongatedFingers'}
    $category = @{INH_BodyFrame='Build'; INH_Sensory='Senses'; INH_Metabolism='Metabolism'; INH_LaborAndCombat='Work and combat'}
    foreach ($cat in $doc.Defs.GeneCategoryDef) { $cat.label = $category[[string]$cat.defName] }
    $labels = @{}
    foreach ($gene in $doc.Defs.GeneDef) {
        $id = [string]$gene.defName
        $parts = $id.Split('_')
        $extra = $parts[3] -eq 'H7'
        $key = if ($extra) { $parts[4] } else { $parts[3] }
        if (!$byKey[$key] -or !$short[$key]) { throw "Missing icon or label for $id" }
        $path = 'Inheritance/UI/Genes/' + $byKey[$key]
        if (!(Test-Path -LiteralPath (Join-Path $coreRoot "Textures/$path.png"))) {
            $path = 'UI/Icons/Genes/Gene_' + $fallback[[string]$gene.displayCategory]
        }
        $gene.iconPath = $path
        $label = $short[$key]
        if ($extra) { $label = $prefix[$parts[2]] + ' ' + $label }
        elseif ($parts[4] -eq 'Improved') { $label += '+' }
        elseif ($parts[4] -eq 'Advanced') { $label += '++' }
        elseif ($parts[4] -eq 'Specialized') { $label += '*' }
        if ($labels[$label]) { throw "Duplicate English gene label $label" }
        $labels[$label] = $true
        $stats = foreach ($stat in $gene.SelectNodes('statOffsets/*|statFactors/*')) {
            $name = ($stat.Name -creplace '([a-z])([A-Z])','$1 $2') -replace '_',' '
            $name = $name -replace 'Comfy Temperature Min','Minimum comfortable temperature' -replace 'Comfy Temperature Max','Maximum comfortable temperature' -replace 'Shooting Accuracy Pawn','Shooting accuracy'
            $name.ToLowerInvariant()
        }
        $full = [string]$gene.label
        $gene.label = $label
        $origin = $parts[2]
        $gene.description = "$full ($origin). This trait affects " + ($stats -join ' and ') + '.'
    }
}

function Get-CompactGeneLabelJa([string]$id, [string]$label) {
    if ($id -match '_H7_') {
        return ($label -replace '^(星墓|鉄樹|炉|白冠|潮環|空標)の','$1' -replace 'エネルギー調節','活力調節')
    }
    $label = $label -replace '毛皮と角の機動骨格','毛角骨格' -replace '高地低酸素適応','高地適応'
    $label = $label -replace '集中感覚','集中' -replace '船乗りの握力','水夫握力' -replace '者の握力','握力' -replace 'の握力','握力'
    return ($label -replace '^(強化|改良)(.+)$','$2改' -replace '^高度(.+)$','$1上' -replace '^特化(.+)$','$1極')
}
