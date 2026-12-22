# Batch 97A release documents

`ReleaseDocsGeneratorModel.Generate(kind, language)` returns a complete LF-delimited document in English or Japanese. `kind` selects the Workshop description, module guide or release notes. Counts and module requirements come from the current in-process catalogs; the release and target-game versions are explicit release constants.

`Validate(document, kind, language)` is a closed-world check against a fresh canonical document. It rejects all edits, including harmless formatting and independently accurate prose. It is not a general natural-language fact checker, and it does not establish native game behavior or verify the provenance of catalog definitions. Unexpected DLC or HAR/Anomaly module contracts cause generation to fail closed. Generated descriptions describe catalog entries and explicitly leave native verification pending.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch97A/Run.ps1`. The fixed source list in `Build/Run-PureTests.ps1` does not include this batch, so the dedicated test is necessary as well.
