"""Rebuild the two OFL fonts from the upstream variable fonts. Requires fonttools."""
from pathlib import Path
import sys
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.fontBuilder import FontBuilder

sources = ['Manrope', 'NotoSansJP', 'NotoSansSC', 'NotoSansKR']
# Unity can find OS fallbacks, so also check the shipped files directly.
def verify_subsets():
    characters = {c for name in ('Passenger.txt', 'Tokyo1980.txt')
                  for c in (Path('Assets/Resources') / name).read_text(encoding='utf-8-sig')
                  if not c.isspace()}
    failed = False
    for weight in (550, 800):
        path = Path(f'Assets/Resources/Shiosai{weight}.ttf')
        with TTFont(path) as font:
            missing = characters - set(map(chr, font.getBestCmap()))
        if missing:
            print(f"{path} missing {''.join(sorted(missing))}", file=sys.stderr)
            failed = True
        else:
            print(f'{path} covers {len(characters)} passenger and route characters')
    if failed:
        raise SystemExit(1)


if len(sys.argv) != 2:
    raise SystemExit('usage: python3 Tools/fonts.py FONT_DIRECTORY | --check')
if sys.argv[1] == '--check':
    verify_subsets()
    raise SystemExit(0)

fonts = [TTFont(Path(sys.argv[1]) / (name+'.ttf')) for name in sources]
text = ''.join(file.read_text() for ext in ('*.cs', 'Passenger.txt', 'Tokyo1980.txt') for file in Path('Assets').rglob(ext))
text += '。次は乗車券精算改札口きっぷうりば出口入口案内普通快速急行茜浜朝凪川森潮彩線なぎ電鉄海電車指定席自由席優先席各駅停車番のりばゆき足もとにご注意くださいこまち花旅水風夕陽温泉祭夏港空山茶花店中街中央南北東西通商店和食海岸珈琲喫茶工房公園駅前発着時分雪雨春秋冬晴海辺号車沿線路図方面行新緑サイダーミルクレモンソーダカフェ毎日波光鉄道乗換降車終点見本運賃窓側閉扉お知らせ印記念一日券大人小児切符韓国語简体中文日本語한국어←↑↓→↖↗↘↙●◆■○▲▼◎★☆・ー〜「」『』￥¥　：／（）×＋…─—–•✓›‹'
points = set(range(32,127)) | set(range(160,592)) | set(range(1024,1328)) | set(map(ord,text))
for weight in (550,800):
    family = 'Shiosai '+str(weight)
    cmap, glyphs, metrics = {}, {'.notdef': TTGlyphPen(None).glyph()}, {'.notdef':(1024,0)}
    for i,font in enumerate(fonts):
        scale = 2048 / font['head'].unitsPerEm * (0.91 if i else 1)
        table = font.getBestCmap()
        glyphset = font.getGlyphSet(location={'wght':weight if not i else weight+40})
        for cp in sorted(points & set(table) - set(cmap)):
            gn = table[cp]
            record = DecomposingRecordingPen(glyphset)
            glyph = glyphset[gn]
            glyph.draw(record)
            pen = TTGlyphPen(None)
            record.replay(TransformPen(pen,(scale,0,0,scale,0,70 if i else 0)))
            g = pen.glyph()
            g.recalcBounds(None)
            name = f'uni{cp:04X}'
            cmap[cp] = name
            glyphs[name] = g
            metrics[name] = (round(scale*glyph.width),g.xMin)
    font = FontBuilder(2048,isTTF=True)
    font.setupGlyphOrder(list(glyphs))
    font.setupCharacterMap(cmap)
    font.setupGlyf(glyphs)
    font.setupHorizontalMetrics(metrics)
    font.setupHorizontalHeader(ascent=2000,descent=-520)
    font.setupNameTable({'familyName':family,'styleName':'Regular','fullName':family,
                         'psName':family.replace(' ',''),'licenseDescription':'SIL Open Font License 1.1',
                         'copyright':'Derived from Manrope and Noto Sans JP, SC, KR. See Licenses.'})
    font.setupOS2(sTypoAscender=2000,sTypoDescender=-520,usWinAscent=2100,usWinDescent=550)
    font.setupPost()
    font.save('Assets/Resources/Shiosai'+str(weight)+'.ttf')
    print(family,len(cmap),'missing:', ''.join(sorted(set(text)-set(map(chr,cmap)))))

verify_subsets()
