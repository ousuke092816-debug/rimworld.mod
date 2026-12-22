# Batch 90A: offline governance projection

`SphereGovernanceCapacityModel` is a standalone planning model, not a runtime
adapter, save migration, or a mechanism that transfers silver. Add direct cities,
then their relay hubs, then delegated sites. Site, city, and relay IDs are unique
within their respective categories; a site's optional relay must belong to its
direct city. IDs are case-sensitive. Snapshot construction is additive; rebuild
the snapshot to represent removals or changed routes.

The following coefficients are provisional assumptions because P04 specifies no
balance formula. Capacity is 5 per direct city plus 2 per relay. A site adds
`1 + distance / 100` load, or `1 + distance / 200` with an assigned relay. Capacity
and load are pooled across the network. Efficiency is 1 at or below capacity;
above capacity it is `capacity / (capacity + (load - capacity) / 10)`.
Collected tax is gross tax times efficiency; upkeep is deducted in full. The
numbers are per whatever common accounting period the caller supplies. There is
no site-count cap and no requirement to have exactly two or three direct cities.

The version 1 XML codec sorts identifiers, validates all fields and references,
prohibits DTDs, and compares a SHA-256 digest of canonical state. The digest
detects accidental or unsigned changes; it is not a keyed authentication code.
Amounts are decimals, with normal `decimal` arithmetic overflow behavior.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch90A\Run.ps1`.
This test is separate because the existing pure runner has a fixed model list.
Tier 1 balance/contract review, native integration, game behavior, and save
compatibility are not established by these offline tests.
