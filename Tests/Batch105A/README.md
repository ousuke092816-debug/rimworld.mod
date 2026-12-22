# Batch 105A medical alert projection

`Run.ps1` compiles the new model and its dedicated tests with the fixed C# 5 compiler, warnings as errors, and `System.Xml`.

The caller supplies each category and severity; there are no implied clinical thresholds or native game dependencies. A resident may appear in multiple categories but must have one site in a given observation set. Duplicate resident/category observations collapse to the highest severity. Alerts sort by descending severity then category; targets sort by descending severity then ordinal resident ID. A target carries both IDs for a caller to resolve against the live game.

The cooldown is per category and resident, measured in caller-supplied ticks from the last activation. A continuously visible condition stays visible. After clearance it is suppressed until that interval expires, unless it exceeds the last emitted severity. An escalation while visible updates that severity without resetting the activation tick. Suppressed and cleared history is retained so the caller can persist it and reappearance cannot evade the cooldown. History grows with distinct resident/category pairs; the API has no per-entry pruning. IDs are opaque, case-sensitive strings. Backward ticks and conflicting sites in one input set are rejected. The caller must provide complete snapshots, a consistent tick source, and clinically appropriate observations.

The codec persists projection history using canonical, strict `System.Xml` and a SHA-256 digest. DTDs are prohibited. The hash detects mismatches; it does not authenticate the data. The model creates neither RimWorld Def XML nor live alerts and does not itself integrate with native jump targets or game saves.
