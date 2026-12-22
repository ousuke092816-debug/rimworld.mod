# Batch 91A contract

This is a detached, pure C# 5 model. Its costs, salvage yields and bonuses are provisional balance assumptions. The host must verify and supply research completions and salvage provenance, apply the returned bonuses in combat, persist the state, and consume the exported XML. No runtime, save, native research or DLC integration is claimed. A claim ID is a caller-supplied token, not proof that salvage exists. Events replay into state and reject impossible order and duplicate claims; canonical XML is structural validation, not authentication, so a rewritten valid history cannot be detected.

The six nodes form a DAG: sensor sweeps precede both hardened bulkheads and purifier relays; bulkheads precede coalition communications, relays precede carapace disruptors, and both communications and disruptors precede the core neutralizer. Native base research costs are 500, 700, 800, 900, 1100 and 1600. The model additionally consumes 2, 3, 4, 5, 6 and 8 caller-supplied research-data units; these extra costs are not enforced by the exported native defs.

Wreck, purified relay and deactivated core claims yield respectively (steel, components, data) of (20,1,2), (35,2,4), and (50,3,6). A claim is atomic, unique by ID and limited by inventory and event caps. Only those source categories are supported. The caller is responsible for controlling eligibility and transferring material to actual game inventories.

Completed research grants additive tactical points capped at 25 percent and adaptation resistance reduction capped at 30 percentage points. `ApplyAdaptationReduction` subtracts those points from a supplied resistance percentage, with a zero floor. These are advisory values and do not independently change battles or guarantee balance. The keyed English/Japanese strings are for consumers of these keys; native def translation requires a separate DefInjected export or adapter.

The state codec accepts only its exact canonical version-1 representation, limits document and event size, prohibits DTDs, resolves no external entities, and replays all events. It deliberately rejects otherwise equivalent XML with different formatting. This is a new standalone format, not a claim of compatibility with a RimWorld save.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch91A\Run.ps1`. The existing fixed-list pure suite does not include this file; the six-target world build collects it automatically.
