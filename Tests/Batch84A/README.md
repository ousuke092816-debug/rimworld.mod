# Batch 84A standalone policy

This planning model is independent of the live game, existing site stock, health, saves and incident systems. Each call advances one day; deliveries arrive before the additional hazard demand. The caller supplies the hazard, and switching or ending it resets the exposure counter. The five supported hazards require no DLC-specific incidents. Assumed per-site daily demands (fuel, food, medicine) are ColdSnap (3,1,0), HeatWave (0,1,1), ToxicFallout (0,1,2), Drought (0,3,0), Blight (0,4,0). None consumes nothing. These are policy assumptions, not measured game balance.

The first two consecutive days are warnings with risk level zero, then the advisory risk increases to a maximum of three; it does not apply injuries or deaths. Outdoor labor pause is recommended for ColdSnap, HeatWave and ToxicFallout. Consumption is capped by stock and shortages accumulate separately. Initial stock plus deliveries equals current stock plus actual consumption for each supply type.

The XML codec accepts only its own canonical representation, prohibits DTDs, bounds input and history, and replays daily inputs before checking the SHA-256 digest. The digest detects inconsistency, not malicious alteration or authenticity. EN/JA cards are advisory projections. Native integration, balance, actual save compatibility, and Tier 1 acceptance require separate validation.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch84A/Run.ps1`. The fixed-list `Build/Run-PureTests.ps1` does not include this new model or test.
