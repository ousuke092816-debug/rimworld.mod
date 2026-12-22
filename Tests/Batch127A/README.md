# Batch 127A contract

`NativeSmokeTestScenarioMatrixModel` provides eight immutable plans for Steam RimWorld 1.7.5033 rev1153. The four single-DLC plans use English. The schema-9 plan uses English and base-only as an explicitly chosen starting configuration; a real migration test must use a preserved, compatible schema-9 save and record its actual mod and DLC requirements. The all-four plan requires Japanese, new game, save, reload and 1,000 ticks. None of these plans records execution or certifies the result.

`PlayerLogVerdictParser.Parse` scans supplied text case-insensitively and reports every matching pattern with its line number and original line. Null, empty and whitespace-only logs are `NotExecuted`; nonempty logs with a match are `Fail`; otherwise the log scan is `Pass`. A clean scan does not establish that the text is an authentic, complete Player.log, that the game or scenario ran, that the correct game version or DLCs were loaded, or that required save and gameplay checks succeeded. It checks only the specified signatures and may flag quoted text. The caller must preserve the original log and independently verify provenance, completion, configuration and all other required evidence.

The XML codec serializes the fixed plan only; it does not serialize or accept test verdicts. It prohibits DTDs and external resolution and rejects altered or extra nodes, attributes, scenarios and version values. `Digest` is SHA-256 over the canonical serialized XML encoded as UTF-8 without a BOM. A digest identifies these bytes; it does not authenticate their source.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch127A\Run.ps1`. This dedicated test is separate from the fixed-input `Build\Run-PureTests.ps1` suite.
