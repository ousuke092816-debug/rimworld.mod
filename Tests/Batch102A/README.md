# Batch 102A contract and test

The adapter is an isolated projection, not a native work tab, saved game, or pawn scheduler. Callers provide nine work skills (-1 means incapable; 0–20 otherwise), passion 0–2, a preferred role, health and fatigue percentages, and a three-bit mask of non-overlapping available shifts. Skill, passion and role determine advisory priorities; 1 is highest, 4 lowest, and a blank cell is unavailable. Only the critical-duty assignments in `Assignments` consume shifts: the other priority cells are suggestions, not additional scheduled work.

The provisional critical duties are doctoring, growing, cooking, hauling and guarding. The matching algorithm maximizes the number covered subject to capability and shift capacity, with deterministic scoring and ID/shift tie breaks. Uncovered duties are explicit when full coverage is impossible. Health below 40 or fatigue at least 80 permits no shifts; health below 70 or fatigue at least 50 permits one; otherwise up to three. The first available shifts up to the cap are used; no per-shift demand or game rules are inferred. These thresholds, critical duties, and the efficiency formula are policy assumptions requiring review.

Canonical XML contains only the input snapshot. Parsing prohibits DTDs, external resolution, unknown data, noncanonical spelling/order and oversized documents; projections are recomputed. SHA-256 hashes UTF-8 canonical XML and is a checksum, not authentication. No RimWorld XML Defs are emitted.

Run the dedicated tests with `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch102A/Run.ps1`. The existing `Build/Run-PureTests.ps1` has a fixed source list and does not include this adapter.
