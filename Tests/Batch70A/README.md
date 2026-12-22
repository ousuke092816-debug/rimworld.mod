# Batch 70A verification

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch70A\Run.ps1` from the repository. This compiles the standalone tests and required model files with the fixed .NET Framework compiler, C# 5, System.Xml and warnings as errors. It writes its executable under `work/batch70a-tests`.

The tests check both language documents, the full 60/300/16 catalogues, 92 distinct gene concepts, representative aptitudes, metabolic costs, glossary terms, audit results and repeat generation. The descriptions express catalogue intent; the catalogue does not prove native game stat effects. The generator returns Keyed XML text and does not install it into the game or attach keys to definitions.
