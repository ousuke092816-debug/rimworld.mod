# Batch 106A contract

This standalone planning model offers three distinct combinations for each of six cultures and four tiers. It accepts only the four DLC bits. The third option rotates through the eligible Biotech, Odyssey and Ideology categories; with none eligible it uses goodwill. Royal favor may replace goodwill when Royalty is present. A seed selects among eligible categories, not a guarantee that every active DLC appears in one quest. Each category is reachable across seeds.

The provisional tier budgets are 600, 1,800, 5,000 and 12,000 model value units. Every choice is allocated exactly its tier budget, split 40/60, including non-material rewards such as goodwill. These numbers and the value of a recruit, favor, blueprint or other reward are policy estimates, not verified RimWorld market prices. Items are abstract categories with budget allocations, not game Defs or actual quantities. A host must choose concrete rewards, price the complete delivered bundle, and reject anything outside its budget; the model alone cannot bound game wealth. It does not inject quests, grant rewards, emit RimWorld Defs, or integrate with saves.

Snapshots are canonical XML, limited to 16,384 characters, parsed with DTDs prohibited. The reader regenerates the offer and requires byte-for-byte canonical agreement, including its SHA-256. The digest is corruption detection, not authentication. A party able to regenerate a snapshot can replace it with another valid offer.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch106A/Run.ps1`. The fixed-list `Build/Run-PureTests.ps1` does not include this file or the new source.
