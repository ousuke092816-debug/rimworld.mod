# Batch 95A load-order guard

`ModLoadOrderCompatibilityModel.Evaluate` accepts active package IDs in load order. IDs are trimmed and compared case-insensitively; duplicates remain visible. `EvaluateEntries` additionally accepts caller-supplied target versions and an explicit 1.6-to-current package identity. A package ID alone does not reveal a release version or whether two differently named packages contain the same files. Unknown third-party dependencies and conflicts are not inferred.

The model follows the existing module graph: Core precedes World, Colony, Settlement, Exchange and content packs; Genes needs Biotech; Starts needs Biotech and Settlement; Species needs Biotech and HAR. The culture prefix is treated as a Core-dependent pack convention. Harmony and the four supported DLCs are optional, but when present the policy places Harmony before RimWorld Core, then the DLCs in Royalty, Ideology, Biotech, Odyssey order before other mods. Anomaly is excluded and makes the report incompatible. The policy is an offline model, not proof of native compatibility or of metadata for unrecognized packs.

Each issue has a code, affected and related IDs, zero-based position, and English/Japanese repair instructions. `IsCompatible` means no issues were found under these rules. The XML codec emits a canonical report and, on reading, prohibits DTDs and external resolution, recomputes all issues from the entries, and rejects any noncanonical or changed report. It intentionally accepts only its own exact canonical serialization.

Run the isolated C# 5, warnings-as-errors tests with `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch95A/Run.ps1`. The existing `Build/Run-PureTests.ps1` has a fixed input list and does not include this model or these tests.
