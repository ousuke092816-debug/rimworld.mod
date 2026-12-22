# Batch 76A standalone model

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch76A\Run.ps1`.
The standard pure-suite runner uses a fixed source list and does not include this model.

These are provisional balance assumptions for the isolated model, not RimWorld rules:

- Each instance represents one site; `DeliverLocal` attests that the caller physically delivered the units there. Transfers, maps and custody are outside this model. Research flags likewise reflect the shared player research state supplied by the caller; callers must synchronize it across sites.
- The next tier consumes 20 × tier steel and 10 × tier wood on starting, and requires 3 × tier worker-days. Work cannot exceed the remaining requirement. Completed cause keys are retained for idempotence. No cancellation or material refund is modeled.
- Daily power is supplied by the caller and treated as a site-wide all-or-nothing capacity. Warehouse and relay tower each require one power per tier; infirmary and workshop require two; perimeter walls require none. Heating requires two power and two fuel per tier, doubled in winter, with one additional unit of each below 0 C and another below -20 C. An unpowered site consumes no fuel. A powered heater consumes up to the available fuel and heats only when its whole requirement is met.
- `PreviewDay` does not mutate stock. Low fuel means at most two additional days remain after the forecast day at its current demand; hypothermia risk is flagged below 0 C if heating fails or low fuel is forecast. This is an early planning alert, not a pawn health simulation.
- XML stores and replays the operations with DTD processing prohibited. SHA-256 detects accidental or uncorrected changes to the canonical event history; it is not an authentication signature. This isolated format has not been integrated into game saves.
