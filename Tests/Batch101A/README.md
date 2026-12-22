# Batch 101A: world overlay projection contract

This standalone model contains no game or Unity references. It produces lightweight ring, tile-path, convoy, and threat-arc descriptors; the caller must map tile IDs to surface geometry and tessellate it. It does not install a game map layer or update campaign state. Route tile adjacency and actual map validity are caller responsibilities. An active convoy occupies a supplied path index; there is no interpolated movement.

The four tier radii are provisional angular radii of 0.025, 0.050, 0.075, and 0.100 radians on the unit sphere, not established gameplay borders. Arc radius is in radians; start and sweep are degrees in a host-defined consistent tangent-plane bearing convention. The host must choose and consistently apply that convention. The six opaque RGBA colors are the existing World overview palette rounded to 8-bit channels in the existing nation order.

At Macro only tier 3 and 4 cities and all threat arcs are visible; Regional adds all cities and routes; Tactical adds active convoy markers. Tile hit testing uses exact tile handles with convoy > city > route > threat center priority and ordinal ID tie-breaking. Arc perimeters, ring interiors and lines between route nodes do not have separate hit targets. Invalid LODs and negative tile IDs are rejected.

Snapshots defensively copy input arrays. Indexed access, visibility tests, ring projection and hit testing allocate no collections on the normal path. The revision receives a caller-supplied lowercase SHA-256 of every campaign input affecting geometry. Geometry for all LODs must be built together; zoom filters at access time. Retain the old geometry until replacement succeeds, capture the revision before a build, and call MarkBuilt with that exact revision afterwards. A return to the last built hash is clean; stale build completions are rejected. Revision objects are not thread-safe and the host must synchronize concurrent access.

The XML codec is strict and canonical, rejects DTDs and noncanonical forms, limits input to 4,000,000 characters, and includes a SHA-256 of the canonical payload. SHA-256 detects accidental modification but is not an authenticity signature. Serialization also rejects output above the input size limit. The codec does not provide RimWorld save integration or emit Defs.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch101A/Run.ps1`. The existing fixed-list pure suite does not include this source or these tests.
