# Batch 120A offline interchange prototype

This model accepts only an `InheritanceSnapshot` document with a numeric `schemaVersion` attribute and exactly one direct child table each named `entities`, `pawns`, `cities`, `goodwill`, `silver`, and `inventory`. Each element child is counted as a record; each silver record requires an invariant decimal `amount` attribute. The tables are compared in full before and after migration, preserving all nested fields and inventory quantities. Optional `researchIds` and `localizationKeys` contain plain text `li` elements. Research conversion is limited to `INH_Research_` identifiers and the legacy `-basics` suffix; localization conversion is limited to the `_Desc` suffix. Conversion collisions are rejected.

An absent DLC environment is recorded as `unknown`, not as four disabled DLCs. An existing rollback hash is preserved; if absent, the model records SHA-256 of the UTF-8 encoding of the supplied text, not of the original file bytes. It does not create a backup. Dry run returns the proposed XML and change list without touching files. XML text formatting may change on migration; schema 10 input is returned byte-for-character unchanged as a .NET string.

This deliberately narrow interchange format is not established as the native RimWorld save format. The existing Scribe header rejects schema 10 and this model is not wired into it. Do not use the result to overwrite a game save. A reviewed native schema, mapping, backup, integration, and save/load tests remain necessary before production migration.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch120A\Run.ps1` for dedicated C# 5 tests. The fixed `Build\Run-PureTests.ps1` source list does not include this file.
