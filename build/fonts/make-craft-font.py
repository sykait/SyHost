# SyHost Craft: Monocraft (OFL 1.1, Idrees Hassan) + the box-drawing, block, braille and symbol glyphs
# that Monocraft lacks, taken from Cascadia Mono (OFL 1.1, Microsoft). Used by the Konami-code easter egg.
# Renamed to "SyHost Craft" (Cascadia Code is a Reserved Font Name; Monocraft has none).
#
#   pip install fonttools
#   python make-craft-font.py Monocraft.ttf CascadiaMono-Regular.ttf ..\..\legacy\fonts\SyHostCraft-Regular.ttf
#
# Monocraft.ttf: https://github.com/IdreesInc/Monocraft/releases (v4.2.1, Monocraft-ttf.zip)
import sys
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.recordingPen import DecomposingRecordingPen

mono_path, casc_path, out_path = sys.argv[1:4]
mono = TTFont(mono_path)
casc = TTFont(casc_path)
mcmap = mono.getBestCmap()
ccmap = casc.getBestCmap()

adv = mono['hmtx']['space'][0]
cadv = casc['hmtx']['space'][0]
mo, co = mono['OS/2'], casc['OS/2']
# Cells must line up: map Cascadia's win ascent/descent box onto Monocraft's, and its advance onto Monocraft's
sx = adv / cadv
sy = (mo.usWinAscent + mo.usWinDescent) / (co.usWinAscent + co.usWinDescent)
dy = -mo.usWinDescent + co.usWinDescent * sy

ranges = [(0x2190, 0x21FF), (0x2200, 0x22FF), (0x2300, 0x23FF), (0x2500, 0x257F), (0x2580, 0x259F),
          (0x25A0, 0x25FF), (0x2600, 0x26FF), (0x2700, 0x27BF), (0x2800, 0x28FF), (0x2B00, 0x2BFF)]
cgs = casc.getGlyphSet()
glyf, hmtx = mono['glyf'], mono['hmtx']
order = list(mono.getGlyphOrder())
added = 0
for lo, hi in ranges:
    for cp in range(lo, hi + 1):
        if cp in mcmap or cp not in ccmap:
            continue
        name = 'syc%04X' % cp
        pen = TTGlyphPen(None)
        rec = DecomposingRecordingPen(cgs)
        cgs[ccmap[cp]].draw(rec)
        rec.replay(TransformPen(pen, (sx, 0, 0, sy, 0, dy)))
        g = pen.glyph()
        order.append(name)
        glyf.glyphOrder = order
        glyf.glyphs[name] = g
        g.recalcBounds(glyf)
        hmtx[name] = (adv, g.xMin if hasattr(g, 'xMin') and g.numberOfContours else 0)
        for t in mono['cmap'].tables:
            if t.isUnicode():
                t.cmap[cp] = name
        added += 1
mono.setGlyphOrder(order)
mono['maxp'].numGlyphs = len(order)

family = 'SyHost Craft'
for rec in list(mono['name'].names):
    if rec.nameID in (1, 4, 16, 21):
        rec.string = family
    elif rec.nameID == 6:
        rec.string = 'SyHostCraft-Regular'
    elif rec.nameID == 3:
        rec.string = 'SyHost Craft Regular 1.0'
mono['name'].setName('Copyright (c) 2022, Idrees Hassan (Monocraft). Box-drawing, block, braille and symbol glyphs: '
                     'Copyright (c) 2019 - Present, Microsoft Corporation (Cascadia Mono).', 0, 3, 1, 0x409)
mono['name'].setName('This Font Software is licensed under the SIL Open Font License, Version 1.1.', 13, 3, 1, 0x409)
mono['name'].setName('https://openfontlicense.org', 14, 3, 1, 0x409)
mono['post'].isFixedPitch = 1
mono.save(out_path)
print('added', added, 'glyphs ->', out_path)
