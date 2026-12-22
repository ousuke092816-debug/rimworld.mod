# Batch 110A exporter contract

`CultureThoughtAndMoodXmlExporter.ExportDefsXml()` returns a UTF-8-declared XML string with 30 core-only memory ThoughtDefs: four events per culture and six shared events. No DLC-only defs, parents, or references are emitted. Durations and mood effects are provisional values, not gameplay balance validation.

`ExportDefInjectedXml(false)` and `ExportDefInjectedXml(true)` return English and Japanese `LanguageData` XML for placement under `Languages/English/DefInjected/ThoughtDef/` and `Languages/Japanese/DefInjected/ThoughtDef/`, respectively. Each stage has both a label and a description translation.

The exporter does not write files into the mod, grant memories, supply situational workers, or subscribe to game events. The integration host must grant the corresponding memory when its event occurs. A memory describing a situation is not continuously evaluated; native event wiring, loading, translation behavior, and game balance require separate validation.

The existing fixed-source `Build/Run-PureTests.ps1` does not include this exporter or its tests. Compile `CultureThoughtAndMoodXmlExporterTests.cs` and `Source/Core/CultureThoughtAndMoodXmlExporter.cs` together with C# 5, System, System.Core and System.Xml to run the isolated deterministic checks.
