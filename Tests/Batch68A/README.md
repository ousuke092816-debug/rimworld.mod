# Batch 68A: offline campaign victory model

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch68A/Run.ps1`.
The fixed-list pure test runner does not include this model.

Six-bit masks represent distinct nations or cultures. Each path has a foundation
stage, a separate prerequisite stage, and an explicit claim, with current
prerequisites rechecked at claim time. This model assumes at least one relic and
one research milestone, at least one direct and one delegated city, and 30
consecutive daily observations of tier-four stability. These thresholds are
offline policy choices pending review, not established game balance.

Observations are caller-supplied snapshots; the model does not authenticate
their source or prove real game events. XML replays all events and rejects
invalid sequences and noncanonical data. SHA-256 detects mismatches but is not
a signature: someone who can replace history and recompute the digest can
invent a self-consistent history. This is not native integration or save
compatibility verification.
