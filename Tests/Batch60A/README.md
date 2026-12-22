# Batch 60A auditor contract

`LocalizationGlossaryAndParityAuditor.Audit` takes two complete keyed XML strings. The key names are case-sensitive and must be direct, unqualified child elements of `LanguageData`. XML itself cannot represent an empty element name; malformed names are reported as `InvalidXml`, and empty or whitespace-only translations as `EmptyValue`. Duplicate entries are errors, even when their values match. Rich text is XML-escaped text, except `<b>` may also be a real nested XML element. DTDs and external entity resolution are prohibited.

Placeholder comparison uses index and occurrence count, disregards order, alignment and format specifier, and understands doubled literal braces. Malformed composite-format braces are errors. Glossary checks are bidirectional for Inheritance Sphere / 継承圏, Reduction Swarm / 還元群, and Delegated / 委任. The excluded DLC name and アノマリー are forbidden in values. This is a bounded terminology check, not a general translation verifier.

Keys ending in `Button` or `Header`, ignoring ASCII case, receive line-length warnings. The default limit is 40 Unicode scalar values per line after supported markup is removed; callers can supply another positive limit. Placeholders count as written because the eventual formatted values are unknown. Warnings do not fail a report. Font width, wrapping, runtime substitutions and other UI keys need separate review.

The report codec stores sorted diagnostics, escapes XML text, and rejects DTDs; a decoded report represents supplied diagnostics, not an authenticated attestation that the source documents were audited. `Run.ps1` runs the focused C# 5 tests separately because the existing pure-test runner has a fixed model list.
