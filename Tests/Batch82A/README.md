# Batch 82A planning contract

The model is independent of native game state and other models. Its caller supplies treaty outcomes and future threat observations; it cannot predict or verify actual waves or movements. Each recon mission detects its supplied observation at scores 50–100, and emits a warning only for a strictly future day. A swarm subject is the threatened nation; a troop subject is the neighboring nation moving troops. Mission and outcome identifiers share a uniqueness domain.

Trust is symmetric for each of the 15 pairs, initially 50. A fulfillment adds 5, a breach subtracts 15, clamped to 0–100. Each elapsed day moves the score one point toward 50 before applying that day's events. These are provisional model policies requiring design review. XML version 1 stores a bounded event history, replayed and compared byte-for-byte as canonical text; the digest is SHA-256 of the canonical XML without its digest attribute. The digest detects corruption but is not authentication.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch82A\Run-Batch82ATests.ps1`. The existing fixed-list pure test runner does not include this model.
