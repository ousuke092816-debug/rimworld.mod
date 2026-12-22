# Batch 87A model contract

This is a standalone planning model. Each accepted refugee reserves one shelter slot and one food slot, and awards one goodwill point to the city of origin. Food slots represent availability reserved for occupancy, not units consumed over time. Only besieged or occupied cities can send new arrivals. Return and resettlement require liberation and explicit voluntary consent. Losses are recorded separately. City liberation is terminal in this model.

All movements transfer people out of hosted counts, preserving `TotalTracked == Hosted + Returned + Resettled + Lost`. City counts, event keys, overflow checks and a 10,000-event limit prevent duplicate application and unsafe arithmetic. Event keys are unique, including after reload; duplicate retries are rejected rather than reapplied. Counts are aggregate, so the caller is responsible for representing actual distinct people.

The initial prisoner counts describe two separate pools, host-held and counterparty-held. Prisoners are outside the tracked refugee population and must not overlap it. One model's prisoner pools belong to a single counterparty, fixed by the first proposal. Both sides must consent before completion, and actual holdings are checked again at completion. These are model assumptions, not native game rules or faction integration.

The XML codec replays all events, rejects DTDs and noncanonical or altered data, and verifies a SHA-256 digest of the serialized state. The digest is an integrity check, not authentication. This model does not connect to game state, actual saves, real-time food consumption, or native diplomacy.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch87A\Run.ps1` for the dedicated C# 5 warnings-as-errors checks. The existing `Build/Run-PureTests.ps1` has a fixed input list and does not include this model.
