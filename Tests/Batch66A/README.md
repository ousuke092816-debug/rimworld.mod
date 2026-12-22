# Batch 66A

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch66A\Run.ps1`.

The standard chain adds a model-only 1:1 processing step for each culture and catalogue material. The final recipes retain the catalogue's material costs; processing, daily capacity and stock are caller-supplied planning assumptions, not native game recipes. Recipe requests are whole batches, processed in deterministic topological order. Inflows arrive before production, and requested exports are capped by remaining stock after production; no inventory is automatically exported. Bottlenecks describe each input whose available quantity is less than the full requested quantity at the moment its recipe is considered. The net report is inflows plus production minus consumption and exports. Checked integer arithmetic fails atomically on overflow.

XML is canonical and rejects other representations, DTDs, unknown content and digest mismatches. SHA-256 is an integrity check, not authentication. This model does not integrate with the game or establish native save compatibility or balance.
