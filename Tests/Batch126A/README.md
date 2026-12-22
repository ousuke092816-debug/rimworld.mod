# Batch 126A publishing metadata

`SteamWorkshopPublishingPackModel.CreateStandard()` returns three immutable release proposals. World and Colony each require Core; neither requires the other. `LoadAfter` also lists the base game and the four optional DLCs; those DLC entries apply only when installed and enabled. DLC compatibility and native game behavior have not been verified. Anomaly is excluded and is not required.

The 640 x 360 preview is a specification only: this model does not create or validate an image, edit About.xml, publish a Workshop item, or establish that a release is ready. Existing About.xml files still identify version 1.6 and mod version 0.4.16. Verify actual packaging and native behavior before publishing. Generated descriptions contain no counts, performance figures, popularity claims or asserted DLC test results. `ValidateDescription` checks exact generated text; it is not a general fact checker. `HasBalancedTags` validates the supported tag subset, not every Steam BBCode feature.

`WorkshopReleaseXmlCodec.Write` creates deterministic canonical XML. Its lowercase SHA-256 is computed over the UTF-8 bytes of the same canonical XML without the `sha256` attribute. `Read` prohibits DTDs, disables external resolution, bounds input, and accepts only the exact canonical string for one of the standard releases, including its digest and generated descriptions. Formatting changes, XML declarations, comments, extra fields and otherwise equivalent XML are intentionally rejected. The digest detects alteration but is not an authenticity signature.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests\Batch126A\Run.ps1` for the dedicated standalone C# 5 tests. The fixed-list `Build\Run-PureTests.ps1` does not include this new model.
