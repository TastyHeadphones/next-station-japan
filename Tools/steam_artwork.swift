#!/usr/bin/env swift
// Run from the repository root on macOS with Swift and Xcode command line tools.
//   swift Tools/steam_artwork.swift [output directory] [optional game capture PNG]
//   swift Tools/steam_artwork.swift OUTPUT --boarding Boarding.mp4 /absolute/path/to/ffmpeg
// Original vector lettering and enamel badge. No installed fonts, browser or network.
// See Docs/StorePage.md and https://partner.steamgames.com/doc/store/assets
// Icon dimensions: https://partner.steamgames.com/doc/store/assets/community

import Foundation
import CoreGraphics
import ImageIO

let args = CommandLine.arguments
let boarding = args.count > 2 && args[2] == "--boarding"
guard boarding ? args.count == 5 : args.count <= 3 else {
    print("Use OUTPUT --boarding Boarding.mp4 /absolute/path/to/ffmpeg or [OUTPUT] [Ogikubo.png]")
    exit(2)
}
let root = URL(fileURLWithPath: args.count > 1 ? args[1] : "Builds/SteamTest/Artwork", isDirectory: true)
let proof = root.appendingPathComponent("Proof", isDirectory: true)
let frame = 266
let source = boarding ? proof.appendingPathComponent("Boarding-\(frame).png")
                      : URL(fileURLWithPath: args.count > 2 ? args[2] : "Builds/SteamTest/Captures/Ogikubo.png")
let files = FileManager.default
try files.createDirectory(at: root, withIntermediateDirectories: true)
let srgb = CGColorSpace(name: CGColorSpace.sRGB)!

// The 30 fps Boarding test spends frames 180–359 on Marunouchi. Decode
// the exact zero-based frame to a temporary still, never a timed seek.
if boarding {
    let clip = URL(fileURLWithPath: args[3])
    guard files.isReadableFile(atPath:clip.path), files.isExecutableFile(atPath:args[4]) else {
        print("Provide a local Boarding.mp4 and an executable FFmpeg path")
        exit(2)
    }
    try files.createDirectory(at: proof, withIntermediateDirectories: true)
    let temp = proof.appendingPathComponent(UUID().uuidString+".png")
    defer { try? files.removeItem(at:temp) }
    let process = Process()
    process.executableURL = URL(fileURLWithPath:args[4])
    process.arguments = ["-nostdin","-loglevel","error","-protocol_whitelist","file","-i",clip.path,
        "-map","0:v:0","-an","-sn","-dn","-vf","select=eq(n\\,\(frame))","-frames:v","1",temp.path]
    try process.run()
    process.waitUntilExit()
    guard process.terminationStatus == 0, files.fileExists(atPath:temp.path),
          let still = CGImageSourceCreateWithURL(temp as CFURL,nil),
          let shot = CGImageSourceCreateImageAtIndex(still,0,nil),
          shot.width == 1920, shot.height == 1080 else {
        print("Expected 1920 × 1080 Boarding frame \(frame)")
        exit(1)
    }
    try Data(contentsOf:temp).write(to:source, options:.atomic)
}

func color(_ value: Int) -> CGColor {
    CGColor(colorSpace: srgb, components: [CGFloat(value >> 16)/255, CGFloat((value >> 8) & 255)/255,
                                          CGFloat(value & 255)/255, 1])!
}
let navy = color(0x102332), cream = color(0xfff0cd), red = color(0xd63c2b)
let routes = [0xcf3431, 0x1e9eba, 0x169569, 0x226aae].map(color)

func render(_ url: URL, _ w: Int, _ h: Int, _ draw: (CGContext) -> Void) {
    let jpeg = url.pathExtension == "jpg"
    let alpha: CGImageAlphaInfo = jpeg ? .noneSkipLast : .premultipliedLast
    let c = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: 4*w,
                      space: srgb, bitmapInfo: alpha.rawValue)!
    c.interpolationQuality = .high
    c.translateBy(x: 0, y: CGFloat(h))
    c.scaleBy(x: 1, y: -1)
    draw(c)
    let image = c.makeImage()!
    let dest = CGImageDestinationCreateWithURL(url as CFURL, (jpeg ? "public.jpeg" : "public.png") as CFString, 1, nil)!
    CGImageDestinationAddImage(dest, image, [kCGImageDestinationLossyCompressionQuality: 0.98] as CFDictionary)
    precondition(CGImageDestinationFinalize(dest), "Could not save \(url.path)")
}

extension CGContext {
    func layer(_ x: CGFloat, _ y: CGFloat, _ scale: CGFloat, _ draw: (CGContext) -> Void) {
        saveGState()
        translateBy(x: x, y: y)
        scaleBy(x: scale, y: scale)
        draw(self)
        restoreGState()
    }
    func box(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ ink: CGColor, _ r: CGFloat = 0) {
        setFillColor(ink)
        addPath(CGPath(roundedRect: CGRect(x: x, y: y, width: w, height: h), cornerWidth: r, cornerHeight: r, transform: nil))
        fillPath()
    }
    func disc(_ x: CGFloat, _ y: CGFloat, _ r: CGFloat, _ ink: CGColor) {
        setFillColor(ink)
        fillEllipse(in: CGRect(x: x-r, y: y-r, width: 2*r, height: 2*r))
    }
    func polygon(_ coords: [CGFloat], _ ink: CGColor) {
        setFillColor(ink)
        addLines(between: stride(from: 0, to: coords.count, by: 2).map { CGPoint(x: coords[$0], y: coords[$0+1]) })
        closePath()
        fillPath()
    }
}

// The front lamp, three panes and twin belt lines echo the game's red commuter train.
func mark(_ c: CGContext) {
    c.disc(128,128,128,navy)
    c.disc(128,128,121,cream)
    c.disc(128,128,115,red)
    c.saveGState()
    c.addEllipse(in: CGRect(x: 12.6,y: 12.6,width: 230.8,height: 230.8))
    c.clip()
    c.polygon([100,163,156,163,238,248,18,248],navy)
    for direction in [1, -1] {
        c.saveGState()
        if direction < 0 { c.translateBy(x: 256, y: 0); c.scaleBy(x: -1, y: 1) }
        c.polygon([93,180,106,180,68,243,44,243],cream)
        c.restoreGState()
    }
    c.restoreGState()
    c.box(53,47,150,148,navy,27)
    c.box(59,53,138,132,cream,21)
    c.box(59,90,138,69,red)
    c.box(59,114,138,22,cream)
    c.box(59,150,138,4,cream)
    c.box(68,80,39,46,navy,6)
    c.box(114,80,28,46,navy,5)
    c.box(149,80,39,46,navy,6)
    c.box(77,64,31,8,navy,2)
    c.box(148,64,31,8,navy,2)
    c.disc(128,64,13,navy)
    c.disc(128,64,8,cream)
    c.disc(81,164,10,navy)
    c.disc(175,164,10,navy)
    c.box(108,170,40,16,navy,3)
}

// Each glyph is drawn on a 100-unit cap height. A pair of numbers draws a line.
// M starts a contour, C takes two control points and an endpoint, Z closes it.
let letters: [Character: (CGFloat,String)] = [
    "N": (76,"M 0 100 0 0 22 0 54 57 54 0 76 0 76 100 54 100 22 43 22 100 Z"),
    "E": (64,"M 0 0 64 0 64 20 23 20 23 40 58 40 58 59 23 59 23 80 64 80 64 100 0 100 Z"),
    "X": (75,"M 0 0 26 0 38 28 51 0 75 0 50 49 75 100 49 100 37 70 24 100 0 100 25 49 Z"),
    "T": (70,"M 0 0 70 0 70 21 47 21 47 100 23 100 23 21 0 21 Z"),
    "S": (68,"M 45 32 C 45 21 41 18 34 18 C 27 18 23 21 23 27 C 23 43 68 35 68 70 C 68 91 55 101 34 101 C 13 101 0 91 0 68 23 68 C 23 78 27 82 35 82 C 42 82 45 79 45 73 C 45 55 1 64 1 28 C 1 9 14 -1 35 -1 C 56 -1 67 10 67 32 Z"),
    "A": (78,"M 0 100 24 0 54 0 78 100 54 100 51 83 26 83 23 100 Z M 30 64 47 64 39 22 Z"),
    "I": (23,"M 0 0 23 0 23 100 0 100 Z"),
    "O": (75,"M 0 35 C 0 10 12 -1 37.5 -1 C 63 -1 75 10 75 35 75 65 C 75 90 63 101 37.5 101 C 12 101 0 90 0 65 Z M 23 35 23 65 C 23 77 27 81 37.5 81 C 48 81 52 77 52 65 52 35 C 52 23 48 19 37.5 19 C 27 19 23 23 23 35 Z"),
    ":": (20,"M 0 28 20 28 20 49 0 49 Z M 0 79 20 79 20 100 0 100 Z"),
    "J": (67,"M 0 59 23 59 23 67 C 23 77 26 81 33 81 C 41 81 43 77 43 68 43 0 67 0 67 68 C 67 91 56 101 33 101 C 11 101 0 90 0 68 Z"),
    "P": (70,"M 0 0 38 0 C 60 0 70 11 70 34 C 70 56 60 67 38 67 24 67 24 100 0 100 Z M 24 20 24 47 35 47 C 44 47 47 42 47 34 C 47 24 43 20 35 20 Z")
]

func glyph(_ char: Character) -> CGPath {
    var tokens = letters[char]!.1.split(separator: " ")[...]
    func value() -> CGFloat { CGFloat(Double(tokens.removeFirst())!) }
    func point() -> CGPoint { CGPoint(x: value(), y: value()) }
    let path = CGMutablePath()
    while let token = tokens.first {
        switch token {
        case "M": tokens.removeFirst(); path.move(to: point())
        case "C":
            tokens.removeFirst()
            let p1 = point(), p2 = point()
            path.addCurve(to: point(), control1: p1, control2: p2)
        case "Z": tokens.removeFirst(); path.closeSubpath()
        default: path.addLine(to: point())
        }
    }
    return path
}

func line(_ text: String, y: CGFloat, height: CGFloat, spacing: CGFloat) -> CGPath {
    var x: CGFloat = 0, previous: Character = " "
    let row = CGMutablePath()
    for letter in text {
        if letter == " " { x += 25; continue }
        if previous == "P" && letter == "A" { x -= 10 }
        if (previous == "T" && letter == "A") || (previous == "A" && letter == "T") { x -= 10 }
        row.addPath(glyph(letter), transform: CGAffineTransform(translationX: x, y: 0))
        x += letters[letter]!.0 + spacing
        previous = letter
    }
    var t = CGAffineTransform(translationX: 15, y: y).scaledBy(x: 850/(x-spacing), y: height/100)
    return row.copy(using: &t)!
}

let title = [line("NEXT STATION:", y: 14, height: 103, spacing: 9),
             line("JAPAN", y: 139, height: 234, spacing: 5)]
func wordmark(_ c: CGContext) {
    c.setStrokeColor(navy)
    c.setLineWidth(19)
    c.setLineJoin(.round)
    c.setFillColor(cream)
    for path in title { c.addPath(path); c.strokePath() }
    for path in title { c.addPath(path); c.fillPath(using: .evenOdd) }
    c.box(6,388,868,46,navy,3)
    for i in 0..<4 { c.box(15+CGFloat(i)*212.5,397,212.5,28,routes[i]) }
}

func output(_ name: String, _ w: Int, _ h: Int, _ draw: (CGContext) -> Void) {
    render(root.appendingPathComponent(name), w, h, draw)
}
output("library_logo.png", 1280, 440) { c in
    c.layer(3,27,386/256,mark)
    c.layer(400,0,1,wordmark)
}
output("wordmark.png", 880, 440, wordmark)
output("shortcut.png", 256, 256, mark)
output("app_icon.jpg", 184, 184) { c in
    c.box(0,0,184,184,navy)
    c.layer(0,0,184/256,mark)
}

// Render every Mac icon at its native size from the original paths.
func macIcon() throws {
    let folder = files.temporaryDirectory.appendingPathComponent(UUID().uuidString + ".iconset", isDirectory: true)
    try files.createDirectory(at: folder, withIntermediateDirectories: false)
    defer { try? files.removeItem(at: folder) }
    for dimension in [16,32,128,256,512] {
        for density in [1,2] {
            let suffix = density == 1 ? "" : "@2x"
            let name = "icon_\(dimension)x\(dimension)\(suffix).png"
            let side = dimension * density
            render(folder.appendingPathComponent(name), side, side) { c in
                c.layer(0,0,CGFloat(side)/256,mark)
            }
        }
    }
    let process = Process()
    process.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil")
    process.arguments = ["-c","icns","-o",root.appendingPathComponent("mac_icon.icns").path,folder.path]
    try process.run()
    process.waitUntilExit()
    precondition(process.terminationStatus == 0, "Unable to create the Mac shortcut icon")
}
try macIcon()

// Place the unaltered, wide game capture as a background layer. The frame clips
// the edges. No redraw of the car, lighting, lettering or station environment.
func capsules(_ shot: CGImage) {
    precondition(shot.width * 9 == shot.height * 16, "Use a 16:9 capture from the Ogikubo camera")
    func place(_ c: CGContext, _ x: CGFloat, _ y: CGFloat, _ h: CGFloat) {
        c.saveGState()
        c.translateBy(x: x, y: y+h)
        c.scaleBy(x: 1, y: -1)
        c.draw(shot, in: CGRect(x: 0, y: 0, width: h*16/9, height: h))
        c.restoreGState()
    }
    func wide(_ file: String, _ width: Int, _ height: Int, small: Bool = false) {
        let w = CGFloat(width), h = CGFloat(height)
        output(file, width, height) { c in
            c.box(0,0,w,h,navy)
            let panel = small ? w*0.566 : w*0.48
            let tilt = h*0.115
            let trainX = (w+panel)/2
            place(c, trainX - h*1.075, 0, h)
            for (offset,ink) in [(h*0.033,red),(h*0.017,cream),(0,navy)] {
                c.polygon([0,0, panel+tilt/2+offset,0, panel-tilt/2+offset,h, 0,h],ink)
            }
            let titleW = panel - h*(small ? 0.108 : 0.137)
            let badge = h*0.344
            let space = (h-badge-titleW/2)/3
            let midX = panel*0.485
            if small {
                c.layer(midX-titleW/2,(h-titleW/2)/2,titleW/880,wordmark)
            } else {
                let midY = space + badge/2
                // Keep the belt lines flush with the diagonal edge.
                func stripe(_ dy: CGFloat, _ thickness: CGFloat, _ ink: CGColor) {
                    let y = midY + h*dy
                    let lower = y + h*thickness
                    func edge(_ at: CGFloat) -> CGFloat { panel+tilt*(0.5-at/h) }
                    c.polygon([0,y, edge(y),y, edge(lower),lower, 0,lower],ink)
                }
                stripe(-0.018,0.026,red)
                stripe(0.015,0.007,cream)
                c.layer(midX-badge/2,space,badge/256,mark)
                c.layer(midX-titleW/2,badge+2*space,titleW/880,wordmark)
            }
        }
    }
    func tall(_ file: String, _ width: Int, _ height: Int) {
        let w = CGFloat(width), h = CGFloat(height)
        output(file, width, height) { c in
            c.box(0,0,w,h,navy)
            let top = w*0.466
            let frameH = max(h-top, w*0.85)
            place(c,w*0.5-frameH*0.991,top-(frameH+top-h)*0.74,frameH)
            c.box(0,0,w,top,navy)
            c.layer(w*0.044,w*0.1,w*0.26/256,mark)
            c.layer(w*0.326,w*0.074,w*0.63/880,wordmark)
            c.box(0,top,w,w*0.012,cream)
            c.box(0,top+w*0.012,w,w*0.013,red)
        }
    }
    wide("header.png",920,430)
    wide("library_header.png",920,430)
    wide("small.png",462,174,small:true)
    wide("main.png",1232,706)
    tall("vertical.png",748,896)
    tall("library_capsule.png",600,900)
}

// Boarding series. The unretouched door and threshold stay clear of the
// ink, including at library aspect ratios. Use normalized camera anchors.
func boardingSeries(_ shot: CGImage) {
    func photo(_ c: CGContext,_ x: CGFloat,_ y: CGFloat,_ w: CGFloat,_ h: CGFloat,_ img: CGImage) {
        c.saveGState()
        c.translateBy(x:x,y:y+h)
        c.scaleBy(x:1,y:-1)
        c.draw(img,in:CGRect(x:0,y:0,width:w,height:h))
        c.restoreGState()
    }
    func shade(_ c: CGContext,_ start: CGPoint,_ end: CGPoint) {
        let colors = [navy,navy.copy(alpha:0.91)!,navy.copy(alpha:0.52)!,navy.copy(alpha:0)!]
        let ink = CGGradient(colorsSpace:srgb,colors:colors as CFArray,locations:[0,0.36,0.7,1])!
        c.drawLinearGradient(ink,start:start,end:end,options:.drawsBeforeStartLocation)
    }
    func wide(_ name: String,_ width: Int,_ height: Int,small: Bool = false) {
        let w = CGFloat(width), h = CGFloat(height)
        output(name,width,height) { c in
            c.box(0,0,w,h,navy)
            let subject = w * (small ? 0.785 : (width == 920 ? 0.734 : 0.704))
            let imageH = h * (small ? 1.235 : 1.04)
            let edge = subject-imageH*0.826
            photo(c,edge,(h-imageH)*0.51,imageH*16/9,imageH,shot)
            shade(c,CGPoint(x:edge,y:h/2),CGPoint(x:subject-0.113*imageH,y:h/2))
            let span = w * (small ? 0.553 : 0.452)
            let x = w * (small ? 0.027 : 0.04)
            if !small {
                // Echo the double belt rail of the car with the enamel
                // badge as a stop, and an open interchange at the far end.
                let r = h*0.139, y = (h-span/2)*0.46, end = x + span*0.962
                c.box(0,y-h*0.016,end,h*0.026,red)
                c.box(0,y+h*0.017,end,h*0.007,cream)
                c.disc(end,y,h*0.029,cream)
                c.disc(end,y,h*0.016,navy)
                c.layer(x+span/2-r,y-r,2*r/256,mark)
            }
            let top = small ? (h-span/2)/2 : h*0.892-span/2
            c.layer(x,top,span/880,wordmark)
        }
    }
    func portrait(_ name: String,_ width: Int,_ height: Int) {
        let w = CGFloat(width), h = CGFloat(height)
        output(name,width,height) { c in
            c.box(0,0,w,h,navy)
            let span = w*0.652, top = h-w*0.403, imageH = top/0.91
            // Preserve the door lamp on the narrower library crop.
            let center = width == 600 ? 0.897 : 0.826
            photo(c,w/2-center*imageH,0,imageH*16/9,imageH,shot)
            shade(c,CGPoint(x:0,y:imageH),CGPoint(x:0,y:imageH*0.79))
            c.layer(w*0.038,top+w*0.023,w*0.258/256,mark)
            c.layer(w*0.306,top,span/880,wordmark)
        }
    }
    wide("header.png",920,430)
    wide("library_header.png",920,430)
    wide("main.png",1232,706)
    wide("small.png",462,174,small:true)
    portrait("vertical.png",748,896)
    portrait("library_capsule.png",600,900)
    // Evaluate the delivered pixels, including a true 120 × 45 scale proof.
    // Keep all review files in their own folder outside the capsule set.
    func load(_ file: String) -> CGImage {
        let input = CGImageSourceCreateWithURL(root.appendingPathComponent(file+".png") as CFURL,nil)!
        return CGImageSourceCreateImageAtIndex(input,0,nil)!
    }
    let small = load("small")
    render(proof.appendingPathComponent("Thumbnail.png"),120,45) { c in
        photo(c,0,0,120,45,small)
    }
    render(proof.appendingPathComponent("Layout.png"),1424,895) { c in
        c.box(0,0,1424,895,color(0xe9e3d2))
        func tile(_ file: String,_ x: CGFloat,_ y: CGFloat,_ w: CGFloat,_ h: CGFloat) {
            photo(c,x,y,w,h,load(file))
        }
        tile("main",20,20,616,353)
        tile("header",20,393,616,288)
        tile("small",20,701,462,174)
        photo(c,499,765,120,45,small)
        tile("vertical",656,20,405,485)
        tile("library_capsule",1081,20,323,485)
        tile("library_header",656,525,748,350)
    }
}

if let origin = CGImageSourceCreateWithURL(source as CFURL, nil),
   let capture = CGImageSourceCreateImageAtIndex(origin, 0, nil) {
    if boarding { boardingSeries(capture) } else { capsules(capture) }
    print("Wrote logos, icons and six capsules in \(root.path)")
} else {
    precondition(args.count < 3, "Could not open game capture \(source.path)")
    print("Wrote logos and icons. To include capsules, supply a game capture at \(source.path)")
}
