// swift Tools/evening_paper.swift FONT_DIRECTORY
// Use the same NotoSansJP.ttf variable source as Tools/fonts.py (Licenses/NotoSansJP.txt).
// Original illustrated newsprint for a folded broadsheet. All dimensions in atlas pixels.
import Foundation
import CoreGraphics
import CoreText
import ImageIO

guard CommandLine.arguments.count == 2 else { fatalError("Supply the local font source directory") }
let source = URL(fileURLWithPath:CommandLine.arguments[1]).appendingPathComponent("NotoSansJP.ttf")
let font = CGFont(CGDataProvider(url:source as CFURL)!)!
let face = CTFontCreateWithGraphicsFont(font,16,nil,nil)
let space = CGColorSpace(name: CGColorSpace.sRGB)!
let c = CGContext(data:nil,width:1536,height:1024,bitsPerComponent:8,bytesPerRow:6144,
                  space:space, bitmapInfo:CGImageAlphaInfo.noneSkipLast.rawValue)!
typealias F = CGFloat
func color(_ hex:Int) -> CGColor {
    CGColor(colorSpace:space,components:[F(hex>>16)/255,F((hex>>8)&255)/255,F(hex&255)/255,1])!
}
let ink=color(0x302e27), body=color(0x444037), cream=color(0xe8e2d0), pale=color(0xbeb9aa)
let gray=color(0x8d897c), red=color(0x803b31)
c.translateBy(x:0,y:1024); c.scaleBy(x:1,y:-1)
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
var seed:UInt32=198010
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
func vertical(_ s:String,_ x:F,_ y:F,_ h:F,_ size:F,_ col:CGColor=ink){
    for (i,g) in s.enumerated(){text(String(g),x,y+h*(F(i)+0.5)/F(s.count),size,size,900,col)}
}
// Read right to left. Keep punctuation in the preceding column, in the upper right of its cell.
func story(_ s:String,_ x:F,_ y:F,_ w:F,_ h:F,_ rows:Int) {
    var columns:[[Character]]=[]
    for g in s {
        if columns.isEmpty || (columns.last!.count >= rows && !"、。".contains(g)){columns.append([])}
        columns[columns.count-1].append(g)
    }
    let dx=w/F(columns.count)
    for (index,col) in columns.enumerated() {
        let step=h/F(max(rows,col.count)), size=min(step*0.97,dx*0.87)
        for (i,g) in col.enumerated() {
            let xx=x+w-(F(index)+0.5)*dx, yy=y+(F(i)+0.5)*step
            if g=="。" {
                oval(xx+size*0.26,yy-size*0.27,size*0.13,size*0.13,body)
                oval(xx+size*0.26,yy-size*0.27,size*0.064,size*0.064,cream)
            } else if g=="、" {
                line(xx+size*0.13,yy-size*0.4,xx+size*0.37,yy-size*0.15,size*0.11,body)
            } else {text(String(g),xx,yy,size,size,510,body)}
        }
    }
}
func header(_ page:String,_ section:String) {
    frame(25,26,718,972,1,body)
    text("昭和五十五年　十月",133,44,18,192,560)
    text(section,381,43,22,292,880)
    text("東京版　　夕刊　（"+page+"）",633,43,17,194,560)
    box(25,58,718,3);box(25,64,718,1)
}
// Ōchanomizu, a plate girder crossing with passing motor cars and a line of roofs.
func crossing(){
    c.saveGState(); c.translateBy(x:39,y:78)
    let w:F=403, h:F=278
    c.clip(to:CGRect(x:0,y:0,width:w,height:h))
    box(0,0,w,h,pale)
    for i in 0..<52 {line(0,F(i)*3,403,F(i)*3,0.95,cream)}
    oval(294,48,31,31,cream)
    for i in 0..<19 {
        let x=F(i)*23, top=48+rand()*52
        box(x,top,22,85,gray);box(x+4,top-6,11,7,gray)
        for j in 0..<4 {for k in 0..<3 {box(x+3+F(k)*6,top+6+F(j)*9,3,5,pale)}}
    }
    for i in 0..<4 {
        let x=67+F(i)*12, y=28-F(i%2)*9
        line(x,y,x+5,y+3,1.5);line(x+5,y+3,x+11,y-2,1.5)
    }
    for _ in 0..<120 {
        let x=rand()*403, top=110+rand()*34
        oval(x,top,rand()*14+4,15,body)
        for _ in 0..<7 {oval(x+rand()*13,top-10+rand()*11,1,1,pale)}
    }
    box(0,160,403,118,gray)
    for _ in 0..<330 {
        let x=rand()*403,y=161+rand()*117
        line(x,y,x+rand()*40,y,rand()*1.5,rand()>0.45 ? pale:cream)
    }
    for x:F in [58,310] {
        box(x,181,29,51,ink);box(x+20,181,9,50,gray)
        for i in 0..<8 {box(x,186+F(i)*5,19,1,pale)}
        box(x-4,226,37,8,ink)
        for _ in 0..<23 {box(x-5+rand()*15,235+rand()*45,rand()*24,1.6,body)}
    }
    line(-5,86,420,86,1.7);line(-5,64,420,64)
    for x:F in [45,226,392]{
        box(x,49,3,118); line(x-15,63,x+17,63,3)
        line(x-15,63,x,77,2);line(x,77,x+17,63,2)
    }
    for x:F in [-117,42,201,360] {
        box(x,111,157,45); box(x+2,113,153,34,cream)
        box(x+2,137,153,6,body);box(x+8,107,140,4)
        for i in 0..<3 {
            let left=x+4+F(i)*50
            frame(left,116,14,30,1.6)
            box(left+2,118,10,13)
            for j in 0..<3 {box(left+17+F(j)*11,118,9,14,body)}
            box(left+16,103,21,5)
        }
        for i in 0..<2 {box(x+22+90*F(i),151,25,10)}
        for a:F in [-1,1] {
            line(x+61,108,x+61+18*a,96,2);line(x+61+18*a,96,x+61,86,2)
        }
    }
    box(0,159,w,27)
    for i in 0..<15 {
        let x=F(i)*30
        line(x,181,x+26,164,2,pale);line(x,164,x+26,181,2,pale)
        box(x,164,2,17,pale)
    }
    for i in 0..<62 {oval(F(i)*7,161,1,1,cream)}
    line(0,190,403,190,3)
    for i in 0..<12 {
        let x=F(i)*9
        line(x,280,x+rand()*22-11,238+rand()*39,2.5)
    }
    c.restoreGState();frame(39,78,w,h,2)
}
func coffee(){
    oval(158,953,95,18);oval(158,949,89,16,cream);oval(158,949,73,12,pale)
    oval(222,905,32,23);oval(222,905,25,16,cream)
    oval(154,914,62,40);oval(154,911,58,39,cream)
    box(92,887,124,29);box(96,887,116,29,cream)
    for i in 0..<13 {let x=F(i)*8;line(106+x,904,116+x*0.78,935,1.5,gray)}
    oval(154,887,62,17);oval(154,887,58,14,cream);oval(154,890,51,10,ink)
    for x:F in [132,151,170] {
        for i in 0..<25 {oval(x+sin(F(i)/5)*5,872-F(i)*1.4,1.8,1.8,gray)}
    }
}

box(0,0,1536,1024,cream)
header("一","街　窓　夕　報")
crossing()
text("秋の日を浴びて川を渡る電車　　御茶ノ水にて",240,378,17,397,580)
box(617,76,113,321)
frame(622,81,103,311,2,cream)
vertical("街窓夕報",674,86,302,73,cream)
vertical("川風に秋を乗せて",568,74,328,44)
vertical("橋の上をゆく電車",513,76,326,36)
vertical("御茶ノ水の夕景",464,89,300,21,red)
box(36,407,697,4)
story("仕事を終えて駅へ急ぐ人の足が、橋のたもとで少しだけ緩む。西へ傾いた日が川面に差し込み、線路の下まで明るく照らしている。長い影を引いた電車が向こう岸へ渡ると、白く光る窓が一枚ずつ水の上を滑っていった。朝から写生をしていた学生は、画用紙の隅に小さな時計を書き入れた。橋を渡る車両の色は時刻によってずいぶん違って見えるのだという。次の一本を待つ間にも、川の色は静かに変わってゆく。",331,423,399,187,11)
line(321,420,321,612)
vertical("土手の小径から",294,420,193,25)
story("坂道を下りると古本の店が並ぶ。軒先の箱には旅の本と絵葉書。店先を掃く主人に聞けば、秋になると川沿いの道を尋ねる客が増えるそうだ。地図を広げた二人連れが、教わったばかりの近道を橋の方へ歩いていく。",37,423,233,187,11)
box(35,622,698,2)
text("駅 前 通 信",639,651,28,170)
box(546,673,185,2)
story("改札の脇に季節の花が届いた。近くの子供たちの育てた小菊が、夕方の売店に明るい色を添えている。",544,681,189,117,8)
line(533,633,533,799)
vertical("小さな音楽会",503,627,180,28)
story("商店街の裏通りにある小さな広場で、週末の夕方に弦楽の演奏会が開かれる。楽器を持ち寄るのは近所に勤める会社員と学生たち。昼休みに集まっては一曲ずつ音を合わせてきた。今回は古い映画の音楽を中心に、客席からの注文にも応じる予定。空き箱に布をかぶせた腰掛けも用意する。雨の場合は向かいの店の二階で。",37,636,438,163,10)
frame(37,817,694,167,3);frame(43,823,682,155)
coffee()
text("帰り道に、手びきの一杯。",483,853,25,370,620)
text("珈 琲　小 窓",488,910,70,397,880)
text("駅前通り　時計店のとなり　　朝七時より",483,959,17,399,630)

c.translateBy(x:768,y:0)
header("二","街窓夕報　　暮 ら し")
box(37,79,694,51)
text("時　計　の　あ　る　風　景",383,104,33,642,850,cream)
vertical("駅前の待ち合わせ",702,140,310,39)
vertical("針の下で交わす約束",650,142,308,24,red)
line(625,144,625,450)
story("駅前の広場で人を待つなら時計の下。そう決めている人は多い。毎週木曜日にここで妹と落ち合うという婦人は、早く着くと花屋の店先を一巡りして、それから小さな文庫本を開く。遅れて来るほうは決まって妹ですと、時計を見上げて笑った。駅の時計を預かるのは通りの角の時計店である。朝はまず店内の時計を合わせ、それから広場へ出る。長針が真上を指すころ、改札から人がどっと出てくる。待っている人の顔はすぐ分かると店の主人はいう。時計を見たあと、同じ方を見つめているからだ。今日も待ち人を見付けた一人が、閉じた本を高く振っている。",273,146,342,298,18)
// Riveted station clock hanging under a stepped platform canopy.
box(39,148,220,262,pale)
for i in 0..<44 {line(40,149+F(i)*6,257,149+F(i)*6,1,gray)}
box(40,150,219,12);box(40,178,219,6)
for i in 0..<7 {line(40+F(i)*31,177,68+F(i)*31,161,4)}
box(138,162,22,54);box(131,205,36,12)
for r:F in [96,90,86,82] {oval(149,300,r,r,r==96||r==86 ? ink:cream)}
for i in 0..<60 {
    let a=F(i)*F.pi/30, r:F=i%5==0 ? 64:72
    line(149+sin(a)*r,300-cos(a)*r,149+sin(a)*78,300-cos(a)*78,i%5==0 ? 4:1.4)
}
for i in 1...12 {
    let a=F(i)*F.pi/6
    text(String(i),149+sin(a)*51,300-cos(a)*51,18,25,790)
}
line(149,300,152,339,8); line(149,300,108,250,5); oval(149,300,8,8); oval(149,300,3,3,cream)
frame(39,148,220,262,2)
text("夕刻の駅前広場",149,430,17,214,610)
box(36,457,696,2);box(36,463,696,1)
vertical("読者の手帳",709,473,168,27)
story("毎朝同じ電車に乗る。窓辺に座ると、線路沿いの家の庭がよく見える。春は白い花、夏は青い実。今は小枝に赤い実がいくつも下がっている。車窓に一瞬しか映らない小さな庭から、私は四季の便りをもらっている。",364,478,318,159,10)
line(353,474,353,640)
vertical("傘の目印",327,475,166,26)
story("似たような黒い傘ばかりで困った父が、柄に小さな鈴を結び付けた。帰りを待つ子供たちは、門の前でかすかな音がすると玄関へ走ってゆく。晴れた日は私が鳴らしてやるのだと母が打ち明けた。",38,478,266,159,10)
box(36,651,696,2)
box(523,663,209,34)
text("秋の散歩道",628,680,23,194,780,cream)
story("古い石段を上がると、いちょうの並木が続く。金色の葉を二、三枚、本の間に挟んで持ち帰るのもよい。",522,707,209,112,8)
line(510,666,510,817)
vertical("古書の市",481,659,164,31)
story("店先にずらりと並んだ木箱をのぞき込むと、見覚えのある青い背表紙があった。子供のころ夢中で読んだ冒険物語だ。巻末に鉛筆で書かれた小さな汽車の絵を見て、前の持ち主も同じ場面が好きだったのかと、思わず顔がほころんだ。",38,668,413,148,9)
frame(37,835,694,148,3)
box(44,843,149,132)
text("沿 線",118,870,31,139,790,cream)
text("文 庫",118,912,34,137,850,cream)
text("十月の新刊",118,956,17,133,640,cream)
text("各駅停車の旅",389,898,51,356,850)
text("一駅ごとに降りてみた。",389,951,22,352,580)
// Three small volumes in perspective, with a rising sun on the cover.
for i in (0...2).reversed(){
    let x=F(592+i*5),y=F(853+i*6)
    box(x,y,102,105,cream);frame(x,y,102,105,2)
    line(x+9,y,x+9,y+105,3)
}
oval(647,893,25,25,red)
for i in 0..<6 {
    let y=923+F(i)*5
    line(610,y,688,y-6,1.7)
}
line(628,950,642,921,2);line(667,948,655,920,2)

// Fixed seed for press grain and a subtle change in paper shade at the folds.
let bytes=c.data!.assumingMemoryBound(to:UInt8.self)
for y in 0..<1024 {
    for x in 0..<1536 {
        let fold = min(abs(y-512),abs(x-768))
        let tone=Int(rand()*12)-6-max(0,6-fold/2)
        let p=y*6144+x*4
        for j in 0..<3 { bytes[p+j]=UInt8(clamping:Int(bytes[p+j])+tone) }
    }
}
let target=URL(fileURLWithPath:"Assets/Resources/Showa/EveningPaper.png")
let out=CGImageDestinationCreateWithURL(target as CFURL,"public.png" as CFString,1,nil)!
CGImageDestinationAddImage(out,c.makeImage()!,nil)
precondition(CGImageDestinationFinalize(out))
print("EveningPaper.png • 1536 × 1024 • 2 pages • \(letters) characters from Noto Sans JP")
