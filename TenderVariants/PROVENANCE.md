# S282 tender CCL sources (imported)

Copied verbatim from Rearranged S282 commit `fb8ec374`
("Add the standalone CCL S282 shortened tender"), present on the S282 3.1.x,
3.2 and b99 lines. Imported on 5 December 2026 because a planned S060
arrangement needs the shortened tender.

- `Extended/ExtendedTenderBuild.cs` - Unity editor entry point that builds
  both the extended and shortened CCL tender packs.
- `Extended/prepare.py` - extractor; use `--shortened` for the short tender.
- `Shortened/README.md`, `Extended/README.md` - specification and build steps.

Identities remain `RearrangedS282_ShortenedTender` / `S282 Shortened Tender`
and the `S282_TENDER_INPUT` / `S282_TENDER_OUTPUT` variables, unchanged.
The S060 tender arrangement recognizes the shortened tender by its canonical
ID. Its CCL pack is authored and installed separately. See the
[S060 tender arrangement handover](../v0.4-work/docs/S060-TENDER.md).
