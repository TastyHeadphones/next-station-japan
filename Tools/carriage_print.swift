// swift Tools/carriage_print.swift FONT_DIRECTORY
// Use the same NotoSansJP.ttf variable source as Tools/fonts.py (Licenses/NotoSansJP.txt).
// Eight original carriage prints in 768 x 512 cells, top row first. All dimensions in atlas pixels.
import Foundation
import CoreGraphics
import CoreText
import ImageIO

guard CommandLine.arguments.count == 2 else { fatalError("Supply the local font source directory") }
let source = URL(fileURLWithPath:CommandLine.arguments[1]).appendingPathComponent("NotoSansJP.ttf")
let font = CGFont(CGDataProvider(url:source as CFURL)!)!
let face = CTFontCreateWithGraphicsFont(font,16,nil,nil)
let space = CGColorSpace(name: CGColorSpace.sRGB)!
let c = CGContext(data:nil,width:1536,height:2048,bitsPerComponent:8,bytesPerRow:6144,
                  space:space, bitmapInfo:CGImageAlphaInfo.noneSkipLast.rawValue)!
typealias F = CGFloat
func color(_ hex:Int) -> CGColor {
    CGColor(colorSpace:space,components:[F(hex>>16)/255,F((hex>>8)&255)/255,F(hex&255)/255,1])!
}
let ink=color(0x302e27), body=color(0x444037), cream=color(0xe8e2d0), pale=color(0xbeb9aa)
let gray=color(0x8d897c), red=color(0x803b31)
c.translateBy(x:0,y:2048); c.scaleBy(x:1,y:-1)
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
func panel(_ index:Int,_ paper:CGColor) {
    c.saveGState()
    c.translateBy(x:F(index%2*768),y:F(index/2*512))
    c.clip(to:CGRect(x:0,y:0,width:768,height:512))
    box(0,0,768,512,paper)
}
func rounded(_ x:F,_ y:F,_ w:F,_ h:F,_ radius:F,_ col:CGColor) {
    c.addPath(CGPath(roundedRect:CGRect(x:x,y:y,width:w,height:h),cornerWidth:radius,cornerHeight:radius,transform:nil))
    c.setFillColor(col);c.fillPath()
}
func shape(_ col:CGColor,_ points:(F,F)...){
    c.beginPath()
    for (i,p) in points.enumerated() {
        let v=CGPoint(x:p.0,y:p.1)
        if i==0 {c.move(to:v)} else {c.addLine(to:v)}
    }
    c.closePath();c.setFillColor(col);c.fillPath()
}
func screw(_ x:F,_ y:F,_ bright:CGColor,_ mid:CGColor,_ dark:CGColor){
    oval(x,y+2,16,16,dark);oval(x,y-1,14,14,bright);oval(x,y,12,12,mid)
    let a=rand()*4
    let dx=cos(a)*10, dy=sin(a)*10
    line(x-dx,y-dy+2,x+dx,y+dy+2,4,bright)
    line(x-dx,y-dy,x+dx,y+dy,4,dark)
}

let vermilion=color(0xb43724), paper=color(0xf6eed4), navy=color(0x174668)
let brick=color(0x83342a)
// Caution decal. An open palm over a pair of sliding door leaves.
panel(0,paper)
rounded(16,16,736,480,32,vermilion)
rounded(27,27,714,458,21,paper)
box(27,329,714,133,vermilion)
rounded(27,360,714,125,21,vermilion)
text("ドアにご注意",384,406,101,665,950,paper)
for sign:F in [-1,1]{
    c.saveGState(); c.translateBy(x:384,y:0);c.scaleBy(x:sign,y:1)
    line(186,171,288,171,32,vermilion)
    shape(vermilion,(134,171),(208,110),(208,232))
    for k in 1...3 { box(289+F(k)*10,155,6,32,vermilion) }
    c.restoreGState()
}
// A white keyline separates the fingers from the door seam.
func palm(_ outline:F,_ col:CGColor) {
    rounded(306-outline,134-outline,160+outline*2,135+outline*2,56+outline,col)
    box(337-outline,210,99+outline*2,85+outline,col)
    c.setLineCap(.round)
    for k in 0..<4 {
        let i=F(k),x=324+i*41
        line(x+2,155,x-8+i*6,[83,61,69,98][k],33+outline*2,col)
    }
    line(335,211,267,151,33+outline*2,col)
    c.setLineCap(.butt)
}
palm(7,paper); palm(0,vermilion)
line(326,282,448,282,8,paper)
box(324,289,124,21,vermilion)
for sign:F in [-1,1] {
    line(384+sign*114,105,384+sign*146,62,9,vermilion)
    line(384+sign*132,121,384+sign*178,88,7,vermilion)
}
c.restoreGState()

// Blue enamel plate, porcelain ground, rubbed edge and slotted fasteners.
panel(1,color(0x9a9786))
rounded(6,6,756,500,32,paper)
rounded(16,16,736,480,24,navy)
rounded(28,28,712,456,15,paper)
for x:F in [51,717] {for y:F in [52,460] {screw(x,y,cream,pale,gray)}}
oval(200,202,143,143,vermilion);oval(200,202,118,118,paper)
box(94,225,206,31,navy)
box(262,225,8,31,paper);box(277,225,6,31,paper)
for x:F in [251,279]{
    c.setLineCap(.round);c.setStrokeColor(navy);c.setLineWidth(11)
    c.move(to:CGPoint(x:x,y:204))
    c.addCurve(to:CGPoint(x:x-39,y:165),control1:CGPoint(x:x,y:172),control2:CGPoint(x:x-16,y:169))
    c.addCurve(to:CGPoint(x:x-79,y:118),control1:CGPoint(x:x-68,y:160),control2:CGPoint(x:x-79,y:145))
    c.strokePath()
    c.setLineCap(.butt)
}
line(107,109,293,295,42,paper);line(102,104,298,300,25,vermilion)
text("禁煙",535,201,210,353,820,navy)
box(77,364,614,5,navy)
text("N O   S M O K I N G",384,416,55,575,780,navy)
c.restoreGState()

// Two-colour leaf cuts over several offset-print landscape inks.
let gold=color(0xe9aa39), lake=color(0x488989), pine=color(0x163c3b)
let ridge=color(0x778671), ochre=color(0xcc6a29),light=color(0xf1d190)
func maple(_ x:F,_ y:F,_ size:F,_ angle:F,_ col:CGColor){
    c.saveGState();c.translateBy(x:x,y:y);c.rotate(by:angle);c.scaleBy(x:size,y:size)
    shape(col,(0,0),(-0.46,0.09),(-0.32,-0.08),(-0.71,-0.19),(-0.43,-0.24),(-0.84,-0.57),
        (-0.4,-0.46),(-0.56,-0.81),(-0.21,-0.57),(-0.12,-0.91),(0,-1.25),
        (0.17,-0.57),(0.5,-0.86),(0.41,-0.47),(0.83,-0.62),(0.4,-0.23),
        (0.7,-0.15),(0.32,-0.09),(0.48,0.1))
    line(0,0,0,0.42,0.037,col)
    line(0,-0.04,0,-0.72,0.024,brick)
    line(0,-0.06,0.38,-0.4,0.022,brick)
    line(0,-0.06,-0.39,-0.4,0.022,brick)
    c.restoreGState()
}
panel(2,paper)
c.saveGState()
c.clip(to:CGRect(x:15,y:15,width:738,height:482))
box(0,0,768,512,light)
for _ in 0..<100 {let x=rand()*740,y=rand()*210;line(x,y,x+rand()*78,y,rand()*2,paper)}
oval(515,126,66,66,color(0xeb6a38))
shape(color(0xb8b076),(0,208),(130,109),(244,191),(339,155),(413,111),(484,155),(510,151),(608,204),(729,93),(768,83),(768,342),(0,342))
shape(ridge,(0,168),(250,97),(316,142),(369,165),(389,165),(488,217),(536,193),(579,178),(684,93),(768,154),(768,336),(0,336))
shape(pine,(0,186),(278,160),(378,205),(451,232),(496,249),(568,225),(676,169),(768,122),(768,361),(0,361))
for _ in 0..<490 {
    let x=rand()*768,y=232+rand()*65-abs(x-480)*0.18
    oval(x,y,rand()*16+3,rand()*10+3,[gold,ochre,vermilion,brick][Int(rand()*4)])
}
box(0,285,768,200,lake)
for _ in 0..<460 {
    let x=rand()*768,y=287+rand()*177
    line(x,y,x+rand()*28,y,rand()*2.6,[pine,light,ridge,cream][Int(rand()*4)])
}
for _ in 0..<80 {
    let y=285+rand()*138,w=rand()*42
    line(515-w,y,515+w,y,rand()*3,light)
}
// A timber lakeside inn, layered tiled roofs and a glowing row of windows.
for i in 0..<3 {
    let x=F(314-i*16),y=F(188+i*38),w=F(118+i*32)
    box(x,y,w,22,paper)
    for j in 0..<(7+i*2) {
        let xx=x+5+F(j)*16
        box(xx,y+3,13,17,ink)
        box(xx+2,y+5,4,13,j%5==0 ? ochre:gold)
        box(xx+7,y+5,4,13,j%5==0 ? ochre:gold)
    }
    let apex=i==0 ? y-28:y-18
    shape(pine,(x-19,y),(x+12,apex),(x+w-12,apex),(x+w+19,y))
    line(x+11,apex,x+w-11,apex,2,light)
    for tile in 0..<20 {
        let u=F(tile)/19
        line(x+13+(w-26)*u,apex+1,x-14+(w+28)*u,y-1,0.8,ridge)
    }
    line(x-17,y,x+w+16,y,5,ink)
    line(x-17,y-3,x+w+16,y-3,1.4,paper)
    line(x-8,y+20,x+w+8,y+20,4,brick)
}
box(246,283,236,8,pine)
for k in 0...7 {box(256+F(k)*30,289,4,13,pine)}
for k in 0..<3 {
    c.setLineCap(.round);c.setLineWidth(3.1);c.setStrokeColor(paper)
    let x=F(319+k*26)
    c.move(to:CGPoint(x:x,y:151))
    c.addCurve(to:CGPoint(x:x-22,y:118),control1:CGPoint(x:x+8,y:130),control2:CGPoint(x:x-17,y:140))
    c.strokePath();c.setLineCap(.butt)
}
// Small sail on the lake.
shape(paper,(539,351),(573,291),(573,351))
shape(gold,(578,351),(578,301),(601,351))
shape(brick,(528,356),(609,356),(598,365),(539,365))
shape(pine,(528,434),(641,393),(753,344),(760,496),(535,456))
for _ in 0..<72 {
    let x=600+rand()*167,y=430-(x-600)*0.48-rand()*23
    oval(x,y,rand()*27+6,rand()*16+4,pine)
}
shape(paper,(0,0),(196,0),(229,87),(212,165),(252,286),(196,421),(0,448))
for i in 0..<4 {text(String(Array("湖畔の秋")[i]),129,73+F(i)*85,82,103,850,i==3 ? vermilion:pine)}
for k in 0...4 {
    let xx=F(560+k*51), yy=F(1+k*16)
    line(768,13,xx,yy,11,brick)
    for _ in 0..<21 {maple(xx+rand()*112-54,yy+rand()*55-9,rand()*26+13,rand()*3.8+1.1,[ochre,vermilion,brick][Int(rand()*3)])}
}
for _ in 0..<26 {maple(374+rand()*416,459-rand()*46,rand()*42+19,rand()*5,[gold,vermilion,ochre][Int(rand()*3)])}
maple(249,89,48,0.72,vermilion);maple(298,119,23,1.4,ochre)
box(0,423,768,89,pine)
text("紅葉が映る　静かな湯宿",181,459,24,300,560,paper)
line(351,442,351,478,2,gold)
text("湖月荘",555,458,54,297,810,paper)
c.restoreGState()
frame(14,14,740,484,2,pine)
c.restoreGState()

// Relief brass lettering, dark recessed enamel and exposed cast rim.
let shadow=color(0x29251e), bronze=color(0x8c6539), brass=color(0xc69b59), gleam=color(0xf6d794)
panel(3,shadow)
rounded(5,7,758,499,44,bronze)
rounded(9,9,750,486,42,gleam)
rounded(13,15,742,478,38,brass)
rounded(29,32,710,446,26,shadow)
rounded(34,38,700,432,22,color(0x463b2b))
rounded(52,52,664,406,19,bronze)
rounded(54,54,660,402,16,brass)
rounded(58,58,652,394,15,shadow)
for x:F in [91,677]{for y:F in [91,419]{screw(x,y,gleam,bronze,ink)}}
func raised(_ s:String,_ x:F,_ y:F,_ h:F,_ w:F,_ weight:Int=860){
    text(s,x+4,y+6,h,w,weight,color(0x130f0c))
    text(s,x+2,y+3,h,w,weight,bronze)
    text(s,x-1,y-2,h,w,weight,gleam)
    text(s,x,y,h,w,weight,brass)
}
raised("和光車輌",383,169,145,529)
box(106,268,556,4,bronze)
box(106,268,556,1,gleam)
box(106,276,556,2,brass)
raised("No.",206,349,75,146)
raised("5 1 8",463,341,121,318)
c.restoreGState()

// Four October campaigns. Layered spot colours keep silhouettes and titles
// distinct even when the card at the next doorway is only 30 pixels across.
let indigo=color(0x152940),sky=color(0x74b4b8),peach=color(0xf5cc9a)
let rust=color(0xb44629), jade=color(0x286455), coal=color(0x1e2525)
func stamp(_ x:F,_ y:F,_ s:String) {
    box(x-21,y-21,42,42,vermilion);frame(x-18,y-18,36,36,2,paper)
    text(s,x,y,29,30,850,paper)
}
// Night concert. Spot-lit trumpet and a tilted keyboard.
panel(4,indigo)
for i in 0..<17 {
    let r=F(220-12*i)
    oval(542,260,r,r,i%2==0 ? color(0x29334a):indigo)
}
for j in 0..<7 {
    let x=468+F(j)*37
    box(x,0,22,F(41+j*7),[rust,gold,cream][j%3])
}
c.saveGState();c.translateBy(x:475,y:237);c.rotate(by:-0.42)
for i in 0..<2 {
    let dy=F(i*4)
    let col=i==0 ? ochre:gold
    c.setStrokeColor(col);c.setLineWidth(14)
    c.addPath(CGPath(roundedRect:CGRect(x:-133,y:dy,width:257,height:75),cornerWidth:35,cornerHeight:35,transform:nil));c.strokePath()
    box(-197,dy,242,13,col)
    shape(col,(41,dy),(140,dy-22),(173,dy-64),(173,dy+68),(140,dy+36),(41,dy+13))
}
oval(176,9,20,70,light);oval(179,9,14,59,brick)
box(-206,-3,15,26,paper)
for j in 0..<3 {
    let x=F(j*40-82)
    rounded(x,-22,24,126,4,gold);box(x+5,-22,4,120,paper)
    box(x+9,-43,6,25,gold);rounded(x-3,-50,30,10,3,cream)
}
c.restoreGState()
text("秋のジャズ",205,110,84,338,890,paper)
text("金曜演奏会",180,205,56,295,660,gold)
text("夜 七時 開演",145,269,29,219,740,peach)
c.saveGState();c.translateBy(x:-9,y:384);c.rotate(by:0.072)
for k in 0..<18 {box(F(k)*45,0,43,166,paper)}
for k in 0..<18 where ![2,6].contains(k%7){box(F(k)*45+30,0,26,76,coal)}
c.restoreGState()
c.restoreGState()

// The October harvest. Cut-paper leaves, stippled persimmons and a deep
// indigo patterned dish. The grain pass below also wears the white border.
panel(5,cream)
box(18,18,732,476,color(0xeadcba))
text("旬 の 味",212,107,84,332,850,pine)
text("甘 い 秋 が 来 た",207,188,33,315,720,brick)
stamp(420,151,"柿")
shape(jade,(658,257),(435,86),(465,77),(598,86),(682,137))
shape(pine,(587,205),(706,42),(733,123),(708,193))
line(439,78,670,207,4,light)
oval(458,432,247,26,color(0xbaad91))
oval(446,370,288,74,navy);oval(446,363,282,65,paper)
for i in 0..<51 {
    let x=F(i)*10-250
    let y=398+26*sqrt(1-x*x/66000)
    line(447+x,y+9,446+x*0.921,y-4,3.4,sky)
}
for (x,y,r):(F,F,F) in [(526,223,98),(337,299,104),(599,318,82),(462,338,86)] {
    oval(x,y,r,r*0.81,rust);oval(x-5,y-7,r-6,r*0.76,color(0xe8752b))
    oval(x-r*0.25,y-r*0.09,r*0.56,r*0.49,color(0xe97e2c))
    for _ in 0..<130 {
        let a=rand()*6.28,b=rand()*r*0.74
        oval(x+cos(a)*b,y+sin(a)*b*0.83,rand()*1.45+0.5,1.3,rand()>0.5 ? light:rust)
    }
    let v=y-r*0.67
    shape(pine,(x-56,v-17),(x-7,v-9),(x+28,v-32),(x+19,v-5),(x+57,v+8),(x+8,v+13),(x-9,v+35),(x-24,v+6))
    line(x-16,v-34,x,v,9,jade)
    oval(x-r*0.53,y-16,9,5,peach)
}
c.restoreGState()

// Sea mist, breaking surf, two fishing boats and a headland beacon.
panel(6,paper)
box(15,15,738,481,sky)
oval(202,146,79,79,vermilion)
for _ in 0..<50 {
    let x=rand()*490,y=rand()*188+18
    box(x,y,rand()*148,rand()*3,cream)
}
box(15,230,738,266,color(0x205877))
for _ in 0..<340 {
    let x=17+rand()*657,y=231+rand()*256
    line(x,y,x+rand()*60,y,rand()*3.5,rand()>0.64 ? sky:indigo)
}
for j in 0...1 {
    c.saveGState();c.translateBy(x:124+F(j)*162,y:284-F(j)*33)
    let r:F=j==0 ? 1:0.66
    c.scaleBy(x:r,y:r)
    shape(indigo,(-59,-6),(68,-6),(42,11),(-41,11))
    shape(paper,(-3,-111),(-47,-15),(-3,-15))
    shape(peach,(4,-63),(43,-16),(4,-16))
    box(-2,-116,4,115,coal);c.restoreGState()
}
shape(indigo,(750,155),(689,194),(559,198),(474,249),(416,260),(352,310),(748,391))
shape(pine,(751,155),(691,189),(551,202),(503,222),(675,239),(750,288))
shape(paper,(538,206),(562,80),(597,80),(621,206))
box(549,79,60,7,coal);box(554,48,50,30,indigo);box(561,53,36,20,gold)
shape(rust,(545,48),(578,24),(613,48))
box(539,131,72,21,vermilion);box(571,176,16,30,indigo)
box(37,39,102,184,indigo)
text("海",88,89,74,87,840,paper);text("へ",88,171,72,88,840,paper)
box(15,381,738,115,cream)
text("潮 風 の 休 日",302,439,63,486,890,indigo)
text("一泊二日",643,438,38,176,850,vermilion)
c.restoreGState()

// Brass lens rings and an evening skyline in the glass.
panel(7,color(0xd9ad48))
box(24,24,720,464,vermilion)
text("旅 と 写 真",356,101,91,621,900,paper)
box(51,173,666,4,light)
text("秋 の 撮 影 会",191,269,49,281,830,paper)
text("十 月　参加者募集",187,345,32,254,670,paper)
line(70,390,303,390,3,light)
for k in 0...8 {
    box(70+F(k)*26,409,16,27,cream)
}
rounded(360,217,348,213,19,coal);box(363,227,342,37,cream)
box(389,200,70,17,indigo)
shape(cream,(462,239),(494,190),(574,190),(612,239))
for i in 0..<7 {
    let r=F([112,105,99,93,89,72,68][i])
    oval(533,337,r,r,[coal,cream,ink,brass,indigo,gold,navy][i])
}
oval(548,341,32,32,ochre)
for k in 0...9 {
    let x=F(k)*11+481,y=F(354)-rand()*34
    box(x,y,11,378-y,indigo)
}
oval(503,301,12,9,cream);oval(518,312,6,6,peach)
box(637,235,48,20,indigo);box(381,273,29,29,rust)
c.restoreGState()

// Seeded print grain. Brushed metal has a wider tonal range and directional scuffs.
let bytes=c.data!.assumingMemoryBound(to:UInt8.self)
for y in 0..<2048 {
    let streak=rand()*6-3
    for x in 0..<1536 {
        let u=F(x%768),v=F(y%512),metal=(512..<1024).contains(y) && x>=768
        let edge=min(u,767-u,v,511-v)
        var tone=(rand()+rand()-1)*(metal ? 23:13)-max(0,12-edge)
        if metal {
            tone += streak+sin((u-v*0.42)*0.012)*9+sin((u+v)*0.03)*3
            if rand()<0.009 {tone-=rand()*45}
        }else if y>=512{tone+=sin(u*1.3+v*1.9)*4}
        let p=y*6144+x*4
        for j in 0..<3 {bytes[p+j]=UInt8(clamping:Int(bytes[p+j])+Int(tone))}
    }
}
let target=URL(fileURLWithPath:"Assets/Resources/Showa/CarriagePrint.png")
let out=CGImageDestinationCreateWithURL(target as CFURL,"public.png" as CFString,1,nil)!
CGImageDestinationAddImage(out,c.makeImage()!,nil)
precondition(CGImageDestinationFinalize(out))
print("CarriagePrint.png • 1536 × 2048 • 8 panels • \(letters) characters checked in Noto Sans JP")
