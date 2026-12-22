# Batch 65A standalone model

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch65A\Run.ps1`.

This is an isolated planning model. The caller supplies a connected tile sequence, territory, relation, occupation and neutral toll; it does not verify the actual world graph or update native game state. The model assumes a 30% hostile ambush risk, one day of weather delay, and a merchant purchase of one cargo unit for two silver when both sides can pay. Silver is conserved across the traveler, merchant and treasury, and homogeneous cargo across traveler and merchant. Occupied legs require an explicit bypass, which avoids their toll and ambush risk; the alternate route itself is supplied by the caller. Swarm skirmishes occur only in Swarm borderlands. The SHA-256 digest checks consistency and is not an authentication signature. XML is canonical and must match a complete replay exactly. Integration, balance, save compatibility and native execution remain unverified.
