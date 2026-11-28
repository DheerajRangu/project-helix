import AppKit
import Foundation

let descriptions = [
    ("GULMOHAR MARKET", "गुलमोहर बाज़ार", "గుల్మోహర్ బజార్", NSColor(srgbRed:0.15,green:0.31,blue:0.25,alpha:1)),
    ("SWARNA CHAI", "स्वर्ण चाय", "స్వర్ణ టీ", NSColor(srgbRed:0.49,green:0.20,blue:0.13,alpha:1)),
    ("NILA GROCER", "नीला किराना", "నీల కిరాణా", NSColor(srgbRed:0.10,green:0.26,blue:0.44,alpha:1)),
    ("RUDRAPUR BUS STOP", "रुद्रपुर बस स्टॉप", "రుద్రాపూర్ బస్ స్టాప్", NSColor(srgbRed:0.40,green:0.30,blue:0.14,alpha:1)),
    ("NEELA CLINIC", "नीला चिकित्सालय", "నీల వైద్యశాల", NSColor(srgbRed:0.20,green:0.36,blue:0.43,alpha:1)),
    ("MANGO COURT", "आम का आँगन", "మామిడి ప్రాంగణం", NSColor(srgbRed:0.30,green:0.35,blue:0.20,alpha:1)),
    ("KADAL GUEST HOUSE", "कडल अतिथि गृह", "కడల్ అతిథి గృహం", NSColor(srgbRed:0.36,green:0.20,blue:0.24,alpha:1)),
    ("KONDA WORKSHOP", "कोंडा कार्यशाला", "కొండ పనిముట్లశాల", NSColor(srgbRed:0.26,green:0.31,blue:0.29,alpha:1))
]
let width = 1024
let row = 128
let bitmap = NSBitmapImageRep(bitmapDataPlanes:nil,pixelsWide:width,pixelsHigh:row*8,bitsPerSample:8,
    samplesPerPixel:4,hasAlpha:true,isPlanar:false,colorSpaceName:.calibratedRGB,bytesPerRow:0,bitsPerPixel:0)!
NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep:bitmap)
let cream = NSColor(srgbRed:0.99,green:0.91,blue:0.73,alpha:1)
for (index,description) in descriptions.enumerated() {
    let y = CGFloat(row*(7-index))
    description.3.setFill()
    NSBezierPath(rect:NSRect(x:0,y:y,width:1024,height:128)).fill()
    cream.withAlphaComponent(0.75).setStroke()
    let border=NSBezierPath(roundedRect:NSRect(x:16,y:y+12,width:992,height:104),xRadius:7,yRadius:7)
    border.lineWidth=2
    border.stroke()
    let title=description.0 as NSString
    title.draw(at:NSPoint(x:49,y:y+57),withAttributes:[.font:NSFont.boldSystemFont(ofSize:39),.foregroundColor:cream])
    let text=(description.1+"     •     "+description.2) as NSString
    text.draw(at:NSPoint(x:52,y:y+21),withAttributes:[.font:NSFont.systemFont(ofSize:27),.foregroundColor:cream])
    let decorative=NSBezierPath(ovalIn:NSRect(x:931,y:y+48,width:29,height:29))
    decorative.lineWidth=2
    decorative.stroke()
}
NSGraphicsContext.restoreGraphicsState()
let output=CommandLine.arguments[1]
try bitmap.representation(using:.png,properties:[:])!.write(to:URL(fileURLWithPath:output))
