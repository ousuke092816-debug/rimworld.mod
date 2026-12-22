# Batch 103A settings persistence contract

This independent model is not yet connected to `RimWorld17ModSettingsWindow`, which persists an unrelated existing contract. It emits no RimWorld defs. Preset values and defaults are model policy choices, not verified game balance.

The newly defined v1 format contains the first seven settings through `PreferredLanguageMode`. V2 adds `UiCompactMode`, `AutoPauseOnCrisisLetter`, and `MaxActiveConvoyRoutes`; migration fills these with standard defaults and preserves the older choices subject to numeric bounds. No compatibility with any other historical settings format is implied. Unsupported versions are rejected. Direct sanitization maps NaN to the standard intensity, clamps infinities, and replaces an undefined language with Auto. The XML format requires finite canonical numeric values, valid enum and boolean tokens, exact schema attributes, no child nodes or DTD, and a matching digest over the raw versioned values before clamping. SHA-256 detects changes but does not authenticate the author. Re-encoding a migrated or clamped snapshot produces canonical v2 XML with a new digest.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch103A\Run.ps1` for the standalone C# 5 warnings-as-errors tests. The fixed source list in `Build\Run-PureTests.ps1` does not include this model or these tests.
