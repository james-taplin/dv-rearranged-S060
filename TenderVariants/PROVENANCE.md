# S282 tender CCL sources (imported)

Copied verbatim from Rearranged S282 `3.2.x-indev-from-3.1.2` at `9ef7b7bd`
("Restore stock hatch and load displays on custom S282 tenders"), the source of
the installed 1.0.5 tender pack. First imported from `fb8ec374` on
5 December 2026; refreshed on 7 December 2026 with `435f73af`, `91f82ed6`,
`6d2c78eb` and `9ef7b7bd` (lights optimizer, controls/buffers/paint, stem and
walkable-collider cleanup, stock hatch and load displays). S282's
`TenderVariants/RADIO.md` covers S282 radio wiring and is not copied.

- `Extended/ExtendedTenderBuild.cs` - Unity editor entry point that builds
  both the extended and shortened CCL tender packs.
- `Extended/prepare.py` - extractor; use `--shortened` for the short tender.
- `Shortened/README.md`, `Extended/README.md` - specification and build steps.

Identities remain `RearrangedS282_ShortenedTender` / `S282 Shortened Tender`
and the `S282_TENDER_INPUT` / `S282_TENDER_OUTPUT` variables, unchanged.
The S060 tender arrangement recognizes the shortened tender by its canonical
ID. Its CCL pack is authored and installed separately. See the
[S060 tender arrangement handover](../v0.4-work/docs/S060-TENDER.md).
