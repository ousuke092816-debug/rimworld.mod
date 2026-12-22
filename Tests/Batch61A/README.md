# Batch 61A offline verification

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch61A/Run.ps1`.
The harness compiles the model with the C# 5 compiler and treats warnings as errors.

`StandardPacks()` returns 22 planned pack roots in dependency order. Genes requires
Biotech; Species requires Biotech and Humanoid Alien Races. `PlannedPaths` names
the intended directories and files, and `LoadFoldersXml()` produces their shared
conditional folder map. Neither call creates or copies any files.

Build an inventory with `ReleaseFile.FromBytes`, then call `CreateStandard`.
`HasRequiredFiles` checks the presence of About, LoadFolders and the three named
assemblies. `ChecksumManifest` takes the caller's complete archive-path-to-bytes
inventory and checks its hashes, About versions, declared dependencies and exact
LoadFolders bytes before producing SHA256SUMS.txt content. The manifest excludes
itself. The caller is responsible for ensuring the inventory includes every
file actually distributed and for creating any needed directories. It does not
verify DLL identity, def validity, game loading, or distribution provenance.

The codec's digest detects accidental or unauthenticated modification; it is not
a signature. It accepts only the canonical XML written by the codec and rejects
DTDs. These tests do not establish native game or save compatibility.
