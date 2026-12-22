# Batch 99A offline grand suite

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch99A\Run.ps1`.
The fixed-list pure suite does not include the new model; this runner compiles it
separately with C# 5 and warnings as errors. Each test file has its own measured
body. The default audit uses synthetic DLC observations, has no asset inventory
or staging evidence, and must fail closed. The overload accepts caller snapshots;
the asset scan tests placeholder rewrites but does not discover filesystem assets
or verify inventory completeness. Missing assets remain violations.

The V2 audit is partial and the Batch 63A full distribution gate is absent. This
model cannot establish all 99 batches, every exporter, native gameplay, actual
assets, release readiness, or evidence authenticity. The quest definitions are
disabled drafts. Release document checks compare the generated documents to the
current catalog contract, not an independent natural-language fact checker.
The canonical SHA-256 codec detects alteration but is not a signature and does not
replay the original observations upon decoding. Native verification is always false.
