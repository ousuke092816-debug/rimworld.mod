# Batch 64A offline regression harness

`Run.ps1` compiles the existing pure-model inputs plus the two independent
military and swarm models, the Batch 64A model, and its test file with the C# 5
compiler and warnings as errors. It does not modify the fixed-list test runner.

`MultiYearRegressionFuzzModel.Run` executes the Cartesian product of the
supplied seed, route-index, and four-supported-DLC mask arrays. It accepts two
to ten simulated years and performs two synthetic events per year. Route index
uses the standard eight-route catalog; roster size affects initial population.
DLC masks select the actual progression model's active milestones. The other
domains consume deterministic synthetic inputs, not native RimWorld state or a
claim that those DLCs or start routes are playable under each subset.

Each case restores an XML wrapper containing PRNG state, counters, and the seven
domain snapshots at its midpoint. It compares a length-framed SHA-256 state
digest both immediately after restore and after independent continuation. The
report codec accepts only its canonical representation, prohibits DTDs and
checks the report digest and field ranges. Digests detect mismatches; they are
not signatures or proof of origin.

The runtime scales with the number of cases, years and event histories. The
small measured two-seed run is not a time guarantee for the 1,024-case input
limit or for other machines. These tests do not establish native game/save
compatibility or Tier 1 acceptance.
