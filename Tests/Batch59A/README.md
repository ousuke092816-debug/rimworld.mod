# Batch 59A model contract

This is an offline planning envelope, not a measurement of RimWorld gameplay.
The catalog supplies species baselines, gene categories, culture, tier and
metabolic efficiency; it does not supply numerical biome adaptation effects.
Consequently the scenario values and coefficients below are model assumptions.
The report evaluates the standard catalog only, including all 96 species and
xenotype combinations in all six scenarios. Gene resolution uses the existing
engine, placing the template in the xenogene layer for this calculation; it
does not model inheritance. Effects already counted in a species baseline are
excluded from the additional bonuses.

Each active base gene weighs 1, each improved gene 1.5. Metabolism-category
Whitecrown and Forge genes extend cold and heat comfort, respectively, by 2 C
per weight, capped at 8 C per side. Labor and sensory genes contribute capped
work and travel bonuses. The food efficiency is biome food availability
divided by species hunger and the engine's food multiplier. Stress is degrees
outside the scenario range plus scenario hardship, less the capped affinity
bonus; work and travel fall with stress. The source lists the six fixed climate,
hardship and supply assumptions and the precise thresholds for each tier.
At every species/xenotype pair the model rejects six Extreme or six Thriving
results. Thriving already includes minimum food, work and travel thresholds.

The XML codec accepts only the exact canonical version 1 output and recreates
the report against the current standard catalog; a future catalog or policy
change therefore requires an explicit version/migration decision. The digest is
SHA-256 over the UTF-8 canonical `matrix` element and is an integrity check,
not an authenticity guarantee. A matching hash alone cannot authorize changed
results. DTD and external resolution are disabled.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch59A/Run.ps1`.
The fixed `Build/Run-PureTests.ps1` model list does not include this model.
