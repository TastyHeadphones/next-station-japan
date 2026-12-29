// Run from the project root with swift Tools/carriage_maps.swift on macOS.
// Typeset a static paper line diagram for each service, in resource order.
// One atlas shared by the whole fleet, with two columns and sixteen rows.
import Foundation
import CoreText
import CoreGraphics
import ImageIO

let base = URL(fileURLWithPath: "Assets/Resources", isDirectory: true)
let rows = try String(contentsOf: base.appendingPathComponent("Tokyo1980.txt"), encoding: .utf8)
    .split(whereSeparator: { $0.isNewline }).map { $0.components(separatedBy: "|") }
let font = CGFont(CGDataProvider(url: base.appendingPathComponent("Shiosai800.ttf") as CFURL)!)!
let space = CGColorSpace(name: CGColorSpace.sRGB)!
let c = CGContext(data: nil, width: 4096, height: 4096, bitsPerComponent: 8, bytesPerRow: 16384,
                  space: space, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
func colour(_ n: Int) -> CGColor {
    return CGColor(colorSpace: space, components: [CGFloat(n >> 16)/255,
        CGFloat(n >> 8 & 255)/255, CGFloat(n & 255)/255, 1])!
}
let black = colour(0x232421), red = colour(0xa42c22), cream = colour(0xf9f1da)
func box(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ ink: CGColor) {
    c.setFillColor(ink)
    c.fill(CGRect(x: x, y: y, width: w, height: h))
}
func type(_ value: String, _ x: CGFloat, _ y: CGFloat, _ height: CGFloat,
          _ width: CGFloat, _ ink: CGColor = black) {
    let face = CTFontCreateWithGraphicsFont(font, height, nil, nil)
    let attrs: [NSAttributedString.Key: Any] = [
        NSAttributedString.Key(kCTFontAttributeName as String): face,
        NSAttributedString.Key(kCTForegroundColorAttributeName as String): ink]
    let line = CTLineCreateWithAttributedString(NSAttributedString(string: value, attributes: attrs))
    let bounds = CTLineGetBoundsWithOptions(line, [.useGlyphPathBounds])
    c.saveGState()
    c.translateBy(x: x, y: y)
    c.scaleBy(x: min(1, width / max(bounds.width, 1)), y: 1)
    c.textMatrix = .identity
    c.textPosition = CGPoint(x: -bounds.midX, y: -bounds.midY)
    CTLineDraw(line, c)
    c.restoreGState()
}

var cards: [(info: [String], names: [String])] = []
for row in rows {
    if row[0].hasPrefix("@") { cards.append((row, [])) }
    else { cards[cards.count-1].names.append(row[0]) }
}
precondition(cards.count <= 32)
box(0, 0, 4096, 4096, cream)
for (i, card) in cards.enumerated() {
    c.saveGState()
    c.translateBy(x: CGFloat(i%2)*2048, y: CGFloat(15-i/2)*256)
    let accent = colour(Int(card.info[3], radix: 16)!)
    let name = card.info[1], stops = card.names
    precondition(stops.count > 1)
    box(16, 12, 316, 232, black)
    box(16, 224, 316, 20, accent)
    type(name, 174, 153, name.count > 6 ? 46 : 62, 272, cream)
    type(card.info[2], 174, 86, 29, 274, cream)
    box(52, 45, 244, 4, accent)
    let dx = min(230, CGFloat(1614) / CGFloat(stops.count - 1))
    let start = 1182 - dx * CGFloat(stops.count - 1) * 0.5
    let step = min(35, 174 / CGFloat(stops.map { $0.count }.max()!), dx * 0.85)
    box(start, 32, dx * CGFloat(stops.count - 1), 17, accent)
    for (index, stop) in stops.enumerated() {
        let x = start + dx * CGFloat(index)
        let terminal = index == 0 || index == stops.count - 1
        for (radius, ink) in [(CGFloat(terminal ? 19 : 14), black), (CGFloat(terminal ? 13 : 9), cream)] {
            c.setFillColor(ink)
            c.fillEllipse(in: CGRect(x: x-radius, y: 40-radius, width: 2*radius, height: 2*radius))
        }
        for (n, letter) in stop.enumerated() {
            type(String(letter), x, 232 - step*(CGFloat(n)+0.5), step*1.06, step, terminal ? red : black)
        }
    }
    c.restoreGState()
}
let url = base.appendingPathComponent("Showa/CarriageMaps.png")
let out = CGImageDestinationCreateWithURL(url as CFURL, "public.png" as CFString, 1, nil)!
CGImageDestinationAddImage(out, c.makeImage()!, nil)
precondition(CGImageDestinationFinalize(out))
print("\(cards.count) route cards, \(cards.reduce(0, { $0 + $1.names.count })) printed stops including the loop closure")
