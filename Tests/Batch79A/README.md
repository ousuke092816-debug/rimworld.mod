# Batch 79A partial offline auditor

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch79A\Run.ps1`.
The fixed-list pure runner does not include this model. The separate runner compiles
the shared pure model list and Batch 79A with C# 5 and warnings as errors.

`EvaluateCompleteSuite` audits the existing partial pack lint, both bilingual
catalogues, the generated main-tab patch, any caller-supplied patches, and a
caller-supplied staging snapshot. The patch validator checks its supported XML
grammar, not whether referenced game definitions exist. Staging does not
independently inspect the target or verify a real backup. The supplied patch list
is not a proven complete inventory.

The required Batch 63A `FullDistributionVerificationModel.cs` and
`FullDistributionGate` do not exist in this workspace; the existing test file
explicitly marks them pending. The existing pack linter is not a substitute and
itself reports missing coverage. Consequently offline readiness is always false;
native verification is always false. The report format requires those limitations
even when reading a report. Its digest detects changes, but does not authenticate
evidence or re-run checks during deserialization. This is a partial implementation,
not a complete release gate.
