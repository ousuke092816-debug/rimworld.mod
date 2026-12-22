# Batch 88A contract

`CultureArtAndTaleXmlExporter` is a standalone, pure C# 5 catalogue. `ExportDefsXml()` returns six independent cultural art rule packs and eight permanent historical, single-pawn tales. The caller must record each tale with a pawn and select/use the cultural rule packs through a game integration layer. The exporter does not install XML into a mod, record events, or connect packs to art generation.

`ExportKeyedXml(false)` and `ExportKeyedXml(true)` return English and Japanese keyed strings with the same 34 keys. Keyed text is for code/UI consumers; it does not automatically translate native Def labels or grammar rules. The generated Defs contain English grammar. DefInjected translations and native language loading have not been implemented or tested.

`ValidateExport` parses XML with DTDs and external resolution disabled and checks the exact generated catalogue; it is not a general-purpose validator for arbitrary RimWorld definitions. `ComputeDigest` hashes the three exported XML strings in Defs, English, Japanese order, encoded as UTF-8 strings with BinaryWriter length prefixes. The digest is a consistency check, not a signature.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch88A\Run.ps1` for the dedicated test. The existing `Build/Run-PureTests.ps1` uses a fixed source list and does not include this exporter.
