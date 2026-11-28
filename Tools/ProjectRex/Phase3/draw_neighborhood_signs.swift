import AppKit
import Foundation

struct Business: Decodable {
    let name: String
    let hindi: String
    let telugu: String
}

struct Neighborhood: Decodable {
    let shops: [Business]
    let stallSigns: [Business]
}

let manifest = try JSONDecoder().decode(Neighborhood.self, from: Data(contentsOf: URL(fileURLWithPath: CommandLine.arguments[1])))
let entries = manifest.shops + manifest.stallSigns
let width = 1024
let row = 80
let image = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: width, pixelsHigh: row * entries.count,
    bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
    colorSpaceName: .calibratedRGB, bytesPerRow: 0, bitsPerPixel: 0)!
let backgrounds: [NSColor] = [
    NSColor(srgbRed: 0.14, green: 0.31, blue: 0.32, alpha: 1),
    NSColor(srgbRed: 0.21, green: 0.33, blue: 0.24, alpha: 1),
    NSColor(srgbRed: 0.46, green: 0.17, blue: 0.13, alpha: 1),
    NSColor(srgbRed: 0.40, green: 0.25, blue: 0.24, alpha: 1),
    NSColor(srgbRed: 0.44, green: 0.28, blue: 0.11, alpha: 1),
    NSColor(srgbRed: 0.15, green: 0.26, blue: 0.41, alpha: 1)
]
let ink = NSColor(srgbRed: 0.98, green: 0.93, blue: 0.78, alpha: 1)
NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: image)
for (index, entry) in entries.enumerated() {
    let y = (entries.count-1-index)*row
    backgrounds[index % backgrounds.count].setFill()
    NSBezierPath(rect: NSRect(x: 0, y: y, width: width, height: row)).fill()
    ink.withAlphaComponent(0.72).setStroke()
    let trim = NSBezierPath(roundedRect: NSRect(x: 21, y: y+8, width: width-42, height: row-16), xRadius: 5, yRadius: 5)
    trim.lineWidth = 1.5
    trim.stroke()
    (entry.name.uppercased() as NSString).draw(at: NSPoint(x: 52, y: y+34),
        withAttributes: [.font: NSFont.boldSystemFont(ofSize: 29), .foregroundColor: ink])
    ("\(entry.hindi)   •   \(entry.telugu)" as NSString).draw(at: NSPoint(x: 54, y: y+8),
        withAttributes: [.font: NSFont.systemFont(ofSize: 21), .foregroundColor: ink])
}
NSGraphicsContext.restoreGraphicsState()
try image.representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: CommandLine.arguments[2]))
