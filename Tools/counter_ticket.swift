// swift Tools/counter_ticket.swift FONT_DIRECTORY
// Original B-size card. 20 px per mm, 25 px bleed and three paper states.
// Uses the same local Noto Sans JP source as Tools/fonts.py.
import Foundation
import CoreGraphics
import CoreText
import ImageIO

guard CommandLine.arguments.count == 2 else { fatalError("Supply the local font source directory") }
let source = URL(fileURLWithPath:CommandLine.arguments[1]).appendingPathComponent("NotoSansJP.ttf")
let font = CGFont(CGDataProvider(url:source as CFURL)!)!
let face = CTFontCreateWithGraphicsFont(font,16,nil,nil)
let space = CGColorSpace(name: CGColorSpace.sRGB)!
let c = CGContext(data:nil,width:1200,height:1650,bitsPerComponent:8,bytesPerRow:4800,
                  space:space, bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
typealias F = CGFloat
func color(_ hex:Int) -> CGColor {
    CGColor(colorSpace:space,components:[F(hex>>16)/255,F((hex>>8)&255)/255,F(hex&255)/255,1])!
}
let ink=color(0x302e27), body=color(0x444037), cream=color(0xe8e2d0), pale=color(0xbeb9aa)
let gray=color(0x8d897c), red=color(0x803b31)
c.translateBy(x:0,y:1650); c.scaleBy(x:1,y:-1)
func box(_ x:F,_ y:F,_ w:F,_ h:F,_ col:CGColor=ink){
    c.setFillColor(col);c.fill(CGRect(x:x,y:y,width:w,height:h))
}
func line(_ x:F,_ y:F,_ u:F,_ v:F,_ w:F=1,_ col:CGColor=ink){
    c.setStrokeColor(col);c.setLineWidth(w)
    c.move(to:CGPoint(x:x,y:y));c.addLine(to:CGPoint(x:u,y:v));c.strokePath()
}
func frame(_ x:F,_ y:F,_ w:F,_ h:F,_ t:F=1,_ col:CGColor=ink){
    c.setStrokeColor(col);c.stroke(CGRect(x:x,y:y,width:w,height:h),width:t)
}
func oval(_ x:F,_ y:F,_ rx:F,_ ry:F,_ col:CGColor=ink){
    c.setFillColor(col);c.fillEllipse(in:CGRect(x:x-rx,y:y-ry,width:2*rx,height:2*ry))
}
var seed:UInt32=1980518
func rand()->F {
    seed=1664525 &* seed &+ 1013904223
    return F(seed>>8)/16777216
}
var letters=0
func text(_ s:String,_ x:F,_ y:F,_ h:F,_ w:F,_ weight:Int=800,_ col:CGColor=ink) {
    if s.trimmingCharacters(in:.whitespaces).isEmpty {return}
    var chars=Array(s.utf16), ids=Array(repeating:CGGlyph(0),count:chars.count)
    precondition(CTFontGetGlyphsForCharacters(face,&chars,&ids,chars.count),"Missing character in "+s)
    letters += s.count
    let attrs = [kCTFontVariationAttribute: [NSNumber(value:0x77676874):weight]] as CFDictionary
    let f=CTFontCreateCopyWithAttributes(face,h,nil,CTFontDescriptorCreateWithAttributes(attrs))
    let a:[NSAttributedString.Key:Any]=[.init(kCTFontAttributeName as String):f,.init(kCTForegroundColorAttributeName as String):col]
    let l=CTLineCreateWithAttributedString(NSAttributedString(string:s,attributes:a))
    let b=CTLineGetBoundsWithOptions(l,[.useGlyphPathBounds])
    c.saveGState(); c.translateBy(x:x,y:y); c.scaleBy(x:min(1,w/max(b.width,1)),y:-1)
    c.textMatrix = .identity; c.textPosition=CGPoint(x:-b.midX,y:-b.midY)
    CTLineDraw(l,c); c.restoreGState()
}
let black=color(0x24241f),faded=color(0x39392e),green=color(0x92b592),scarlet=color(0xb83826)
for row in 0..<3 {
    seed=19801001
    c.saveGState()
    c.translateBy(x:25,y:CGFloat(25+550*row))
    let outline=CGMutablePath()
    outline.addRoundedRect(in:CGRect(x:0,y:0,width:1150,height:500),cornerWidth:7,cornerHeight:7)
    if row>0 {outline.addEllipse(in:CGRect(x:174,y:448,width:96,height:96))}
    c.addPath(outline);c.clip(using:.evenOdd)
    // Trim the round punch where it intersects the edge.
    c.clip(to:CGRect(x:0,y:0,width:1150,height:500))
    box(0,0,1150,500,color(0xe2e2bf))
    for k in 0...8 {
        let y=F(k)*65
        for i in 0...11 {
            let x=F(i)*112-(k%2==0 ? 56:0)
            c.setLineWidth(1.7);c.setStrokeColor(green)
            c.strokeEllipse(in:CGRect(x:x-20,y:y-20,width:40,height:40))
            for j in -3...3 {
                let v=F(j)*3
                c.move(to:CGPoint(x:x+19,y:y+v))
                c.addCurve(to:CGPoint(x:x+93,y:y+v),control1:CGPoint(x:x+56,y:y+v-41),control2:CGPoint(x:x+56,y:y+v+41))
                c.strokePath()
            }
            line(x-11,y-8,x+11,y-8,3,green);line(x,y-8,x,y+10,3,green)
            line(x-9,y+3,x+9,y+3,2,green)
        }
    }
    for _ in 1...21000 {
        let x=rand()*1150,y=rand()*500
        c.setAlpha(0.22*rand())
        line(x,y,x+rand()*7-3,y+rand()*4-2,1+rand(),rand()<0.53 ? cream:gray)
    }
    c.setAlpha(1)
    // Number strip, fine letterpress border, reversed child fare panel.
    line(108,10,108,490,2.4,black)
    line(994,10,994,490,2.4,black)
    text("大 手 町",371,150,133,452,850,black)
    text("から",673,161,68,129,680,black)
    text("80",393,304,164,238,800,black)
    text("円区間",676,322,85,282,820,black)
    text("発 行 当 日 限 り 有 効",524,426,39,535,630,black)
    text("下 車 前 途 無 効",520,40,33,374,630,black)
    frame(864,97,101,232,3,black)
    text("小",915,148,51,67,780,black)
    text("40",915,217,54,87,700,black)
    text("円",915,280,48,77,750,black)
    c.saveGState();c.translateBy(x:54,y:244);c.rotate(by:-F.pi/2+0.009)
    text("55. 10.  1",0,0,77,415,700,faded)
    c.restoreGState()
    c.saveGState();c.translateBy(x:1070,y:258);c.rotate(by:F.pi/2)
    text("帝 京 地 下 鉄",0,-29,38,337,780,black)
    text("0 3 8 7",0,27,51,349,720,faded)
    c.restoreGState()
    if row==2 {
        c.saveGState();c.translateBy(x:899,y:361);c.rotate(by:-0.21);c.setAlpha(0.91)
        for i in [120,110] {
            c.setStrokeColor(scarlet);c.setLineWidth(i==120 ? 6:2)
            let r=F(i);c.strokeEllipse(in:CGRect(x:-r,y:-r,width:r*2,height:r*2))
        }
        line(-96,-54,96,-54,4,scarlet);line(-96,54,96,54,4,scarlet)
        text("東 京",0,-78,37,118,890,scarlet)
        text("乗 車 済",0,0,59,190,900,scarlet)
        text("55.10.1",0,79,32,121,800,scarlet)
        c.restoreGState()
    }
    c.restoreGState()
}
// Keep the edge grain and the roller impressions consistent through the clip.
let bytes=c.data!.assumingMemoryBound(to:UInt8.self)
for y in 0..<550 {
    for x in 0..<1200 {
        let d=min(min(x-25,1174-x),min(y-25,524-y))
        let noise=rand()+rand()+rand()-1.5
        let patina=F(max(0,22-d))/22
        let inkLoss=rand()<0.025 ? rand()*100:0
        for r in 0..<3 {
            let p=(y+r*550)*4800+x*4
            if bytes[p+3] != 255 { continue }
            let tone=noise*18-patina*(18+rand()*54)+(bytes[p]<198 ? inkLoss:0)
            for j in 0..<3 {bytes[p+j]=UInt8(clamping:Int(bytes[p+j])+Int(tone))}
        }
    }
}
let target=URL(fileURLWithPath:"Assets/Resources/Showa/CounterTicket.png")
let out=CGImageDestinationCreateWithURL(target as CFURL,"public.png" as CFString,1,nil)!
CGImageDestinationAddImage(out,c.makeImage()!,nil)
precondition(CGImageDestinationFinalize(out))
print("CounterTicket.png • 1200 × 1650 • \(letters) characters checked in Noto Sans JP")
