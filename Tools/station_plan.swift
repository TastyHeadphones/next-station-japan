// swift Tools/station_plan.swift FONT_DIRECTORY
// Original printed schematic, in station metres projected by
// StationPlan.cs. Noto Sans JP from the same OFL source as Tools/fonts.py.
// X points east and Z north. Offset each lower level to expose the stairs.
import Foundation
import CoreGraphics
import CoreText
import ImageIO

guard CommandLine.arguments.count == 2 else { fatalError("Supply the local font source directory") }
let source = URL(fileURLWithPath:CommandLine.arguments[1]).appendingPathComponent("NotoSansJP.ttf")
let font = CGFont(CGDataProvider(url:source as CFURL)!)!
let face = CTFontCreateWithGraphicsFont(font,16,nil,nil)
let space = CGColorSpace(name: CGColorSpace.sRGB)!
let c = CGContext(data:nil,width:2000,height:1100,bitsPerComponent:8,bytesPerRow:8000,
                  space:space, bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
typealias F = CGFloat
func color(_ hex:Int) -> CGColor {
    CGColor(colorSpace:space,components:[F(hex>>16)/255,F((hex>>8)&255)/255,F(hex&255)/255,1])!
}
let ink=color(0x302e27), body=color(0x444037), cream=color(0xe8e2d0), pale=color(0xbeb9aa)
let gray=color(0x8d897c), red=color(0x803b31)
c.translateBy(x:0,y:1100); c.scaleBy(x:2,y:-2)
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
let stock=color(0xf5edcf), night=color(0x1a3436), dark=color(0x162929)
let m=color(0xb83224),t=color(0x0086ac),k=color(0x007650),i=color(0x254f89)
let path=color(0x9c8560),palePath=color(0xd6c7a4),paper=color(0xfffbe8)
box(0,0,1000,550,stock)
for j in 1...32 {
    let x=F(j)*31
    for row in 3...15 {oval(x,F(row)*31,0.7,0.7,palePath)}
}
frame(9,9,982,532,1.7,night)
box(9,9,982,55,night)
text("大 手 町 駅",108,36,29,161,800,stock)
line(209,21,209,52,1.2,stock)
text("乗換案内図",302,36,23,135,750,stock)
text("ŌTEMACHI    /    INTERCHANGE",553,36,19,293,700,stock)
text("昭和 55 年 10 月",899,36,16,153,600,stock)
box(9,63,982,3,m)
func x(_ u:F,_ l:Int=1)->F {172+1.9*u+(l>1 ? 30:0)}
func y(_ v:F,_ l:Int=1)->F {307-0.76*v+(l>2 ? 51:0)}
typealias Site=(F,F)
func corridor(_ pts:[Site],_ l:Int=1){
    for (w,c0) in [(F(11),path),(F(8),palePath)] {
        for (p,q) in zip(pts,pts.dropFirst()){
            line(x(p.0,l),y(p.1,l),x(q.0,l),y(q.1,l),w,c0)
        }
    }
}
c.setLineCap(.round); c.setLineJoin(.round)
corridor([(-28,-218),(-28,-67),(0,-67)])
corridor([(0,-92),(0,96),(30,96),(30,183),(219,183)])
corridor([(0,0),(172,0),(172,183)])
corridor([(172,0),(172,-4),(185,-4)])
corridor([(205,285),(219,285)])
corridor([(196,-4),(201,-4),(201,0),(347,0)],2)
func bar(_ u:F,_ v:F,_ a:F,_ b:F,_ col:CGColor,_ l:Int=2){
    line(x(u,l),y(v,l),x(a,l),y(b,l),19,paper)
    line(x(u,l),y(v,l),x(a,l),y(b,l),15,col)
}
bar(218.73,290,218.73,185,m)
bar(205.27,290,205.27,185,m)
bar(0,104,0,-104,k)
bar(-28,-64,-28,-223,i)
bar(151,0,361,0,t,3)
func stair(_ u:F,_ v:F,_ a:F,_ b:F,_ floor:Int=1){
    let l=floor+1
    let p=x(u,floor),q=y(v,floor),s=x(a,l),r=y(b,l)
    let w=hypot(s-p,r-q)
    c.saveGState();c.translateBy(x:p,y:q);c.rotate(by:atan2(r-q,s-p))
    box(0,-5,w,10,paper);frame(0,-5,w,10,1.25,night)
    let count=Int(w/4)
    for j in 1..<count {line(F(j)*w/F(count),-4,F(j)*w/F(count),4,1,night)}
    c.restoreGState()
}
for u in [F(205.27),218.73] {
    stair(u,285,u,274);stair(u,183,u,202)
}
stair(0,91,0,77);stair(0,6,0,21);stair(0,-91,0,-77)
stair(-28,-71,-28,-85);stair(-28,-214,-28,-199)
stair(185,-4,196,-4)
stair(206,0,220,0,2);stair(347,0,332,0,2)
func badge(_ xx:F,_ yy:F,_ jp:String,_ name:String,_ col:CGColor,_ level:String){
    oval(xx,yy,12,12,col);oval(xx,yy,6.5,6.5,stock)
    text(jp,xx+83,yy-7,21,106,850,dark)
    text(name,xx+83,yy+15,14,110,650,col)
    box(xx+149,yy-14,43,28,col)
    text(level,xx+170,yy,14,38,800,paper)
}
func track(_ xx:F,_ yy:F,_ n:String,_ jp:String,_ en:String,_ col:CGColor){
    box(xx,yy-12,23,24,col);text(n,xx+11.5,yy,16,21,800,paper)
    text(jp,xx+78,yy-7,14,102,800,night)
    text(en,xx+78,yy+9,12,105,600,dark)
}
badge(697,114,"丸ノ内線","Marunouchi",m,"B2F")
track(688,170,"1","荻窪","Ogikubo",m);track(831,170,"2","池袋","Ikebukuro",m)
badge(278,254,"千代田線","Chiyoda",k,"B2F")
track(229,355,"5","代々木上原","Yoyogi-uehara",k);track(361,355,"6","綾瀬","Ayase",k)
badge(267,420,"三田線","Mita",i,"B2F")
track(229,468,"1","三田","Mita",i);track(361,468,"2","西高島平","Nishi-takashimadaira",i)
badge(662,413,"東西線","Tōzai",t,"B3F")
track(630,465,"3","西船橋","Nishi-funabashi",t);track(781,465,"4","中野","Nakano",t)
text("大手町ビル",361,145,17,152,750,night)
text("Ōtemachi Building",361,191,13,170,600,night)
text("B1F",315,283,14,82,800,night)
text("B2F",736,286,14,80,800,night)
text("地下通路    Passage",736,331,13,174,600,night)
text("B1F",524,221,14,43,800,night)
line(26,496,974,496,1,gray)
oval(50,518,8,8,m);oval(50,518,3,3,paper)
text("現在地   You are here",159,517,15,188,700,night)
box(301,512,34,11,palePath);text("通 路   Passage",420,517,15,138,700,night)
for j in 0...6 {box(561+F(j)*5,511,1.5,13,night)}
frame(561,511,31,13,1,night);text("階 段   Stairs",669,517,15,130,700,night)
text("略図   Not to scale",896,517,14,166,600,dark)
text("北",71,102,19,37,800,night)
line(71,124,71,173,2,night)
line(71,124,63,144,2,night);line(71,124,79,144,2,night)
text("N",71,193,14,36,700,night)
let target=URL(fileURLWithPath:"Assets/Resources/Showa/StationPlan.png")
let out=CGImageDestinationCreateWithURL(target as CFURL,"public.png" as CFString,1,nil)!
CGImageDestinationAddImage(out,c.makeImage()!,nil)
precondition(CGImageDestinationFinalize(out))
print("StationPlan.png • 2000 × 1100 • \(letters) characters checked in Noto Sans JP")
