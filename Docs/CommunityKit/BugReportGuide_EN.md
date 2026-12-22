# Reporting an Inheritance Sphere bug

On Windows, use PowerShell to create a diagnostic ZIP. Close the game and use the log from immediately after reproducing the problem. The script is in this project's `Tools` folder.

```powershell
& 'C:\path\to\Collect-PlayerBugReportBundle.ps1' -OutputZip "$env:USERPROFILE\Desktop\Inheritance-report.zip" -SavePath 'C:\path\to\your-save.rws'
```

Replace the paths with your own. Omit `-SavePath` and its value if save information is unnecessary. Existing ZIPs are not overwritten. If the log or configuration is elsewhere, add `-PlayerLog 'path to log' -ModsConfig 'path to config'`. If execution is restricted, verify that the script came from a trusted source and follow your administrator's or environment's execution policy.

The ZIP contains `Player.log` and `ModsConfig.xml` with paths replaced, an excerpt containing only Inheritance Sphere save schema numbers, and a review notice. It does not include the full save. If the component or schema is absent, the excerpt says so.

**Open the ZIP and review every file before sharing.** Automatic replacement is incomplete. Logs and mod lists can still contain usernames, other path formats, email addresses, tokens, server names, or other private information. Remove anything unnecessary and do not share the ZIP if it contains information you do not want disclosed. Creating the ZIP does not send it.

Include the game and mod versions, which of Royalty / Ideology / Biotech / Odyssey are active, reproduction steps, and expected and actual results. Attach the ZIP yourself only to a trusted reporting destination.
