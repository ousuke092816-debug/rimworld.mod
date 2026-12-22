# Batch 117A policy and verification

This standalone model does not schedule native raids or enforce gameplay. Its consumer must persist and enforce its complete ordered history, supplying the actual wave end tick. Cooldown cannot protect waves scheduled through other systems. SHA-256 detects inconsistent content, not a maliciously recomputed state or authentic history.

The existing catalog defines Scout (50), Striker (160), Sapper (110), SiegeBreaker (450), and NodeCommander (280), with respective budget-share caps 100%, 50%, 35%, 35%, and 30%. Here Sapper is the Breacher role, SiegeBreaker is HiveGuard, and NodeCommander is Catalyst. These are explicit role mappings, not new PawnKindDefs. Role unlocks follow the legacy catalog phase order: Scout early; Striker and Sapper mid; NodeCommander late; SiegeBreaker endgame. Specialist allocations cycle deterministically before Scouts fill the remainder. Points 35 through 49 produce a nondeployable preview because no existing kind costs less than 50.

Arrival modes unlock in listed order at 35, 801, 2501, and 6001 points. All waves of 801 or more points are treated as major; mid, late and endgame cooldowns are 60000, 90000 and 120000 ticks after wave end. Those thresholds, durations and the composition algorithm are balancing assumptions requiring game and Tier 1 review. No XML Def is emitted.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch117A\Run.ps1`. The existing fixed-list pure suite does not compile this file; the separate tests cover it directly.
