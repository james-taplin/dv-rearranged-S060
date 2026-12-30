# Provenance

Forked from Rearranged S282 commit 858ea11d9e64e3c586688eee57a6ee98072b4f62
(TenderVariants/Extended, short tender 1.0.7, including 8ea24f6b physical
shovel and 858ea11d desktop target). The original 1.0.5 import in sibling
folders is unchanged. prepare.py is the upstream extractor. The editor
builder is renamed and limited to the short identity. atlas.py remaps
the extracted body slots before Unity recalculates tangents. The fork
adds a named Unity export, comparison views and offline checks, including
the adapted upstream check_shovel.py. The optional paint integration in
v0.4-work follows RearrangedS282/TenderPaint.cs with S060 material sets
and direct sharing of the locomotive skin.

Credits to JimTaplin for the tender packs and Rearranged S282 work,
SatiricRug (Peter Schinske) for the original Rearranged S282, Derail Valley
Modding for the template, the CCL team for Car Creator and the importer,
and Skin Manager contributors for the optional skin API. Upstream MIT
notices are retained in v0.4-work/LICENSE. The locomotive and tender
meshes and texture inputs come from Altfuture's Derail Valley on the
builder's machine. No extracted game assets are included in source.
