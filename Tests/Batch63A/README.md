# Batch 63A: partial offline distribution audit

`FullDistributionGate.EvaluateAll()` runs the existing pack lint, checks the
content plan and its English/Japanese pairs, checks the world-object exporter,
load-folder template, biome planning matrix, and a balance audit with no supplied
measurements or reviewed envelopes. It records hashes and sorted statuses.

The counts describe parsed generated content-plan XML and the world-object
export (plus the load-folder template). Def counts are direct Def elements with
a `defName`; translation keys count English keys in pairs passing the existing
localization auditor. They do not establish full Def schema or native validity.
The content scan is limited to these inputs. The model does not inspect a real
archive or filesystem, prove exporter or patch inventory completeness, verify
all cross references or packaging bytes, or prove zero excluded DLC across a
complete distribution. The existing lint itself reports missing ScenarioDefs,
RecipeDefs, an incident adapter and incomplete external reference coverage. The
balance audit lacks reviewed data. Therefore `Passed` and `ZeroAnomalyProven`
are always false. Later verification requires an expanded input contract and
reviewed implementation; this prototype cannot yield a distribution PASS.

The codec rejects DTDs and noncanonical or altered reports and re-evaluates
current generated inputs on read. Its digest detects changes, not authorship.
It is not a historical snapshot reader: changes in the generated catalogs can
make a previously saved report unreadable.

`FullDistributionGateTests.cs` is a standalone C# 5 test harness, compiled with
the original pure runner's model list, its stubs and this new model. The fixed
pure runner does not include this model. The harness includes deterministic
replay, DTD and tamper rejection; its measured body took 399 ms in this run.
