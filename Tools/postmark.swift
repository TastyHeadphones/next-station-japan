// swift Tools/postmark.swift | gzip -9n > Assets/Resources/Postmark.bytes
// A small monochrome printing face for the postcard writer, which runs off the
// main thread. All glyphs come from the project's OFL subset, never system fonts.
import Foundation
import CoreGraphics
import CoreText

let base = "Assets/Resources/"
let list = try String(contentsOfFile: base + "Tokyo1980.txt", encoding: .utf8)
let extra = "潮彩線朝凪川森茜浜Shiosai Asanagi Kawamori Akanehama→.0123456789: /"
let letters = Set((list + extra).utf16).filter { $0 >= 32 }.sorted()
let fontUrl = URL(fileURLWithPath: base + "Shiosai800.ttf")
let font = CTFontCreateWithGraphicsFont(CGFont(CGDataProvider(url: fontUrl as CFURL)!)!, 52, nil, nil)
let ctx = CGContext(data: nil, width: 64, height: 64, bitsPerComponent: 8, bytesPerRow: 64,
                    space: CGColorSpaceCreateDeviceGray(), bitmapInfo: CGImageAlphaInfo.none.rawValue)!
ctx.setShouldSmoothFonts(false)
ctx.setAllowsFontSmoothing(false)
ctx.setShouldAntialias(true)
var output = Data()
for var letter in letters {
    var glyph = CGGlyph(0)
    guard CTFontGetGlyphsForCharacters(font, &letter, &glyph, 1) else {fatalError("Missing glyph \(letter)")}
    let advance = CTFontGetAdvancesForGlyphs(font, .horizontal, &glyph, nil, 1)
    var baseline = CGPoint(x: 5, y: 14)
    ctx.setFillColor(gray: 0, alpha: 1)
    ctx.fill(CGRect(x: 0, y: 0, width: 64, height: 64))
    ctx.setFillColor(gray: 1, alpha: 1)
    CTFontDrawGlyphs(font, &glyph, &baseline, 1, ctx)
    output.append(UInt8(letter & 255))
    output.append(UInt8(letter >> 8))
    output.append(UInt8(advance.rounded()))
    output.append(ctx.data!.assumingMemoryBound(to: UInt8.self), count: 4096)
}
FileHandle.standardOutput.write(output)
