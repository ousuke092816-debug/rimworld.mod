# Batch 55A offline model

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch55A\Run.ps1`.
The fixed model list in `Build/Run-PureTests.ps1` does not include Batch 55A.

The four policies are opaque caller-provided identifiers. Site defaults are copied when cloned; resident overrides remain attached to the resident across site moves. Kinship edges are directed records; either direction counts for determining family proximity, and multiple records involving the same relative count once. An unmodeled relative or a resident in custody counts as separated. Records can be added but the model has no removal/reset operation.

One day must follow the resident's previous day. Morale is clamped to 0–100. The daily change is `(food - 50) / 10` (integer division toward zero), plus 3 for a festival, plus `harmony / 25` when multiple cultures are present outside custody, minus each work hour above eight, plus up to three present relatives and minus up to three separated relatives. These numbers are planning assumptions, not native game behavior.

The XML codec accepts its own canonical version 1 encoding only, forbids DTDs, and rejects unknown content or mismatched SHA-256. Its digest detects changes; it does not authenticate state or prove that an external source supplied every original relationship. This model is not connected to pawn custody, native saves, UI, or the delegated-life clock. Native integration, save compatibility, and Tier 1 final review remain separate work.
