# Batch 92A contract

`FourDlcSynergyMatrixModel.Audit` requires one caller-supplied observation for every four-bit DLC mask, in Royalty, Ideology, Biotech, Odyssey bit order. Each observation reports base and save operation, exact feature names and pairwise synergy names, gene and xenotype counts, and required DLCs. Only the four supported DLC names and the fixed feature/pair vocabulary are accepted; an Anomaly dependency or feature is rejected. A dependency on an inactive DLC fails the applicable state. Observations are inputs, not independently collected evidence. `CreateExpectedObservation` is a test fixture and must not be treated as a game observation.

For each supported mask the auditor also runs the existing progression model, creates one historical completion per active DLC, serializes and reloads it, checks each single-DLC removal and reactivation, and checks that the records remain unchanged. This tests the pure progression model, not actual RimWorld saves or other feature-specific histories. The 16 Anomaly-bearing request states exercise `AcceptRequest` rejection; they do not test a running game.

The report codec requires its own canonical XML representation, prohibits DTDs and external resolution, replays all derived results, and checks a SHA-256 digest. The digest detects accidental or unsynchronized changes; it is not an authenticated signature.

Run the independent C# 5 tests with `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch92A/Run.ps1`. The fixed-list `Build/Run-PureTests.ps1` does not include this model or these tests.
