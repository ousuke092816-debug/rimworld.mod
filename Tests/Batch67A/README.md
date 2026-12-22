# Batch 67A offline model

The model accepts immutable caller-supplied snapshots for six roles. Skills are integers 0–20; passions are None, Minor or Major. Health is supplied as three separate flags. A fresh snapshot and model are required when health, staffing or skills change; the model does not observe game state or mutate native residents.

Within each site, Medical then Guarding demand is filled first, followed by the site's primary role and the remaining roles in enum order. For each role, eligible local workers are ranked by descending skill, then descending passion, then ordinal ID. Each worker receives at most one role per shift. This greedy policy is deterministic but does not guarantee globally optimal skill matching. Throughput is an abstract planning score `shiftHours * (skill + 1)` per assigned worker, not physical production or an established RimWorld formula. Caller-supplied demand controls alerts; critical understaffing covers Medical and Guarding. No minimum qualification is implied.

XML is a canonical snapshot of the complete scheduling inputs, with SHA-256 over the digest-free canonical payload; assignments and throughput are recomputed on load. The codec rejects DTDs, noncanonical documents, unknown content, altered digests, and invalid values. A digest detects inconsistency but does not authenticate a document. Role priorities, throughput, and the meaning of health flags are policy assumptions requiring review. There is no integration with game execution, persistence, custody, or native DLC systems.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch67A\Run.ps1`. The fixed-list `Build\Run-PureTests.ps1` does not include this model.
