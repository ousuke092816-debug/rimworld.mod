# Batch 74A: beginner tutorial progress

The model records explicit completions in the seven specified steps, in order. A cause key can be replayed only for its original step; a new key for an already completed step and a reused key for a different step are rejected. Dismissal hides the current card but does not prevent recording a completion; re-enabling preserves progress. The caller decides whether the described action actually occurred. The model does not perform or block gameplay, recovery, UI navigation, eligibility checks, or save integration.

Cards are fixed English (`en`) and Japanese (`ja`) guidance, not a claim that the described screen or operation is available in a particular game. In particular, alternate rescue and city districts require their own implementation and eligibility checks. The delegated-life next-day boundary follows the P04 plan.

`BeginnerTutorialXmlCodec` uses a versioned, bounded System.Xml document, rejects DTDs and unknown structure, and verifies a SHA-256 digest over the enabled flag and ordered completions. The digest detects accidental changes; it is not an authenticity signature. It is a standalone format and does not change existing saves.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Batch74A/Run.ps1` for the independent C# 5 warnings-as-errors checks. The existing pure test runner has a fixed source list and does not include this model.
