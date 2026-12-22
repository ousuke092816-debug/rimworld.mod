# Batch 123A verification, 2026-12-12

- Dedicated C# 5 `/warnaserror+` tests: 32,521 checks passed in 242 ms. The test includes deterministic replay, 18 baseline trajectories, daily bounds, stress outcomes, XML corruption and DTD rejection.
- Requested `Build/Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-batch123a-verify`: all six targets built without diagnostics. Installed reference version is **1.7.5036 rev31**, not requested 1.7.5033 rev1153. Exact-version build remains unverified.
- Requested `Build/Run-PureTests.ps1`: 11,347 passed, 0 failed, 76,976 ms. Its fixed list does not include the new simulator; the dedicated test covers that file.
- Workflow preflight: `work/batch123a-preflight/Summary.md`, inputs verified; build was run separately. The session provides no `get_usage_limits` tool, so usage observations are unavailable.
- This model's scenario assumptions, especially synthetic victory observations and assumed round-trip prices, do not establish real gameplay reachability or prove the BUG-015 fix. Native integration, game balance, exact-version testing, and Tier 1 acceptance remain open. See README for the contract.
