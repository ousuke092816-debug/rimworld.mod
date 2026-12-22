# Batch 75A policy and verification

The model is standalone and does not connect to the game, native inventories, existing diplomacy, or saves. Its numbers are provisional design assumptions for Tier 1 review; callers must supply trustworthy holdings, war start day, and occupied-city count.

- The six nations respectively prefer Art, Woodcraft, Metalcraft, Ceremonial, Maritime, and Astronomy at 150% of a fixed 100 silver per item. Each rejects the next category in that list, wrapping around. Other crafts are valued at 100%; silver is valued at face value.
- Each 15-day quadrum has a separate cumulative favor calculation: the first 1,000 weighted silver is credited at 100%, the next 2,000 at 50%, and further value at 10%. Every 100 credited silver produces one relation point, with at most 20 points per quadrum. Cumulative calculation makes splitting identical gifts ineffective. Accepted gifts transfer fully even when the cap or relation maximum is reached.
- During war gifts are blocked. Player-paid ceasefire reparations cost 500 + 20 per day of war + 300 per occupied city + 10 per point of negative relation. Payment transfers silver without changing relation and explicitly changes War to Ceasefire. No opposite payer or separate ceasefire negotiation is modeled.
- Cause keys cover both operations, return the original receipt only for an exact retry, and reject conflicts. Rejected operations do not consume assets or keys. The model tracks both sides' category inventories and silver.
- State is serialized as canonical XML. Deserialization prohibits DTDs, replays all events, and requires exact canonical output and a matching SHA-256 digest. The digest is an integrity check, not authentication. At most 10,000 events and 16,000,000 XML characters are accepted.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch75A/Run.ps1` for the separate C# 5 warnings-as-errors harness. `Build/Run-PureTests.ps1` has a fixed source list and does not include this model.
