# Translator starter guide

The supported expansions are Royalty, Ideology, Biotech, and Odyssey. Consult `TranslationGlossary_Master.csv` for the prescribed names. The current CSV contains the ten specified names only; it is not yet a complete UI terminology index.

Use each module's `Languages/English` as a reference. Preserve the `Keyed` and `DefInjected` structure, XML element names, and keys in the target language. Translate values and preserve the spelling and number of placeholders such as `{0}`, `{NAME}`, and `[PAWN]`. Escape XML special characters.

Run the following once per module, using language directories as the two roots:

```powershell
powershell -NoProfile -File Tools\Test-CommunityTranslationPack.ps1 -ReferenceRoot <reference-directory> -TranslationRoot <translation-directory>
```

The check covers XML syntax, duplicate, missing and extra keys, empty values, and some placeholder forms. Review meaning, presentation, other token forms, and in-game behavior separately.
