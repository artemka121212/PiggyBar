import AppKit
import Foundation

struct Rgb {
    let r: UInt8
    let g: UInt8
    let b: UInt8
    func nsColor(_ alpha: CGFloat = 1.0) -> NSColor {
        return NSColor(srgbRed: CGFloat(r) / 255.0, green: CGFloat(g) / 255.0, blue: CGFloat(b) / 255.0, alpha: alpha)
    }
}

struct PigPalette {
    var outline = Rgb(r: 92, g: 30, b: 56)
    var body = Rgb(r: 255, g: 158, b: 196)
    var light = Rgb(r: 255, g: 204, b: 226)
    var shade = Rgb(r: 222, g: 108, b: 154)
    var snout = Rgb(r: 255, g: 122, b: 164)
    var ear = Rgb(r: 240, g: 92, b: 146)
    var dark = Rgb(r: 72, g: 26, b: 44)
    var eye = Rgb(r: 24, g: 16, b: 28)
    var extra = Rgb(r: 255, g: 220, b: 110)
}

enum PixelPigs {
    static let logicalHeight = 14

    static func logicalWidth(for pet: PigCharacter) -> Int {
        return pet == .family ? 27 : 20
    }

    static let treeWidth = 13

    private static let bodyA: [String] = [
        "....................",
        "....OO......OO......",
        "...OEEO....OEEO.....",
        "...OEEOOOOOOEEO.....",
        "..OBBBBBBBBBBBBO....",
        "..OBLLLLLLLLBBBO....",
        ".OOBBBBBBBBWEBBBOSS.",
        "SSOBBBBBBBBBBBBBSSSS",
        ".OOBBBBBBBBSSSSSSO..",
        "..OBBDDDDDDDDDBBO...",
        "..OBBBBBBBBBBBBBO...",
        "...OOOBBBOOBBBOO....",
        "....OHOOO..OHOOO....",
        "....................",
    ]

    private static let bodyB: [String] = [
        "....................",
        "....................",
        "....OO......OO......",
        "...OEEO....OEEO.....",
        "...OEEOOOOOOEEO.....",
        "..OBBBBBBBBBBBBO....",
        ".OOBLLLLLLLWEBBOSS..",
        "SSOBBBBBBBBBBBBBSSSS",
        ".OOBBBBBBBBSSSSSSO..",
        "..OBBDDDDDDDDDBBO...",
        "..OBBBBBBBBBBBBBO...",
        "..OOBBBOO..OOBBBO...",
        "..OHHOOO....OHHOOO..",
        "....................",
    ]

    private static let catBody: [String] = [
        "....................",
        "...OO........OO.....",
        "..OEEO......OEEO....",
        "..OEEBOOOOOOBEEO....",
        "..OBBBBBBBBBBBBO....",
        "..OBLLLLLLLLLLBO....",
        ".OOBBBBBBBBWBBBBO...",
        "O.OBBBBBBBBEBBBBSSO.",
        "O.OBBBBBBBBBBBBBNO..",
        "..OBBDDDDDDDDDBBO...",
        "..OBBBBBBBBBBBBBO...",
        "...OOBBBO..OOBBBO...",
        "...OHHOOO..OHHOOO...",
        "....................",
    ]

    private static let treeArt: [String] = [
        "......X......",
        ".....XXX.....",
        "......G......",
        ".....GGG.....",
        "....GGRGG....",
        "....GGGGG....",
        "...GGBGGGG...",
        "...GGGGYGG...",
        "..GGRGGGGGG..",
        "..GGGGGBGGG..",
        ".GGGGYGGGGRG.",
        ".....DDD.....",
        "...LLDDDLL...",
        ".............",
    ]

    static func computeMood(cpuPct: Float, gpuPct: Float, isPetted: Bool) -> PigMood {
        if isPetted { return .happy }
        let peak = max(cpuPct, gpuPct)
        if peak >= 75 { return .turbo }
        if peak >= 45 { return .sprint }
        if peak >= 18 { return .trot }
        return .chill
    }

    static func moodLabel(_ mood: PigMood, lp: LangPack) -> String {
        switch mood {
        case .happy: return lp.moodHappy
        case .turbo: return lp.moodTurbo
        case .sprint: return lp.moodSprint
        case .trot: return lp.moodTrot
        case .chill: return lp.moodChill
        }
    }

    static func statusQuip(_ pet: PigCharacter, mood: PigMood, snap: TelemetrySnapshot, newYear: Bool, lp: LangPack, oinkCount: Int) -> String {
        if mood == .happy {
            if !lp.petQuips.isEmpty && (oinkCount % 3) != 1 {
                return lp.petQuips[abs(oinkCount) % lp.petQuips.count]
            }
            switch pet {
            case .ginger, .tuxedo: return lp.quipHappyCat
            case .corgi, .husky: return lp.quipHappyDog
            case .fox, .bunny, .duck: return lp.quipHappyFriend
            default: return lp.quipHappyPig
            }
        }
        if mood == .turbo { return String(format: lp.quipTurboFmt, snap.cpuPct, snap.gpuPct) }
        if snap.ramPct >= 82 { return String(format: lp.quipRamFmt, snap.ramUsedGb) }
        if mood == .sprint { return lp.quipSprint }
        if newYear { return lp.quipNewYear }
        if snap.vpnUp { return String(format: lp.quipVpnFmt, snap.vpnCountry.isEmpty ? "ON" : snap.vpnCountry) }
        if mood == .trot { return lp.quipTrot }
        return lp.quipChill
    }

    static func palette(for pet: PigCharacter) -> PigPalette {
        var p = PigPalette()
        switch pet {
        case .boar:
            p.outline = Rgb(r: 58, g: 36, b: 24); p.body = Rgb(r: 146, g: 96, b: 64)
            p.light = Rgb(r: 194, g: 138, b: 96); p.shade = Rgb(r: 108, g: 66, b: 42)
            p.snout = Rgb(r: 224, g: 146, b: 138); p.ear = Rgb(r: 186, g: 112, b: 84)
            p.dark = Rgb(r: 50, g: 34, b: 26); p.extra = Rgb(r: 244, g: 242, b: 228)
        case .cyber:
            p.outline = Rgb(r: 36, g: 24, b: 86); p.body = Rgb(r: 170, g: 92, b: 255)
            p.light = Rgb(r: 224, g: 174, b: 255); p.shade = Rgb(r: 120, g: 52, b: 210)
            p.snout = Rgb(r: 0, g: 228, b: 255); p.ear = Rgb(r: 255, g: 82, b: 196)
            p.dark = Rgb(r: 40, g: 22, b: 78); p.eye = Rgb(r: 0, g: 255, b: 240)
            p.extra = Rgb(r: 0, g: 245, b: 255)
        case .goldie:
            p.outline = Rgb(r: 108, g: 64, b: 16); p.body = Rgb(r: 255, g: 204, b: 64)
            p.light = Rgb(r: 255, g: 238, b: 142); p.shade = Rgb(r: 222, g: 152, b: 30)
            p.snout = Rgb(r: 255, g: 164, b: 82); p.ear = Rgb(r: 246, g: 178, b: 46)
            p.dark = Rgb(r: 92, g: 54, b: 14); p.extra = Rgb(r: 255, g: 248, b: 180)
        case .ginger:
            p.outline = Rgb(r: 96, g: 44, b: 16); p.body = Rgb(r: 244, g: 148, b: 56)
            p.light = Rgb(r: 255, g: 198, b: 124); p.shade = Rgb(r: 206, g: 102, b: 32)
            p.snout = Rgb(r: 255, g: 226, b: 196); p.ear = Rgb(r: 255, g: 176, b: 140)
            p.dark = Rgb(r: 94, g: 46, b: 18); p.eye = Rgb(r: 42, g: 212, b: 118)
        case .tuxedo:
            p.outline = Rgb(r: 22, g: 24, b: 34); p.body = Rgb(r: 52, g: 56, b: 72)
            p.light = Rgb(r: 242, g: 246, b: 255); p.shade = Rgb(r: 34, g: 38, b: 52)
            p.snout = Rgb(r: 248, g: 250, b: 255); p.ear = Rgb(r: 234, g: 144, b: 170)
            p.dark = Rgb(r: 240, g: 244, b: 252); p.eye = Rgb(r: 255, g: 206, b: 64)
        case .corgi:
            p.outline = Rgb(r: 86, g: 48, b: 22); p.body = Rgb(r: 234, g: 142, b: 62)
            p.light = Rgb(r: 252, g: 244, b: 232); p.shade = Rgb(r: 196, g: 104, b: 40)
            p.snout = Rgb(r: 252, g: 244, b: 232); p.ear = Rgb(r: 238, g: 158, b: 128)
            p.dark = Rgb(r: 80, g: 44, b: 22); p.extra = Rgb(r: 236, g: 62, b: 76)
        case .husky:
            p.outline = Rgb(r: 36, g: 42, b: 56); p.body = Rgb(r: 112, g: 124, b: 144)
            p.light = Rgb(r: 242, g: 246, b: 252); p.shade = Rgb(r: 72, g: 82, b: 100)
            p.snout = Rgb(r: 240, g: 244, b: 250); p.ear = Rgb(r: 178, g: 186, b: 204)
            p.dark = Rgb(r: 42, g: 48, b: 62); p.eye = Rgb(r: 72, g: 202, b: 255)
        case .fox:
            p.outline = Rgb(r: 92, g: 34, b: 14); p.body = Rgb(r: 238, g: 106, b: 36)
            p.light = Rgb(r: 255, g: 178, b: 108); p.shade = Rgb(r: 194, g: 72, b: 22)
            p.snout = Rgb(r: 248, g: 242, b: 234); p.ear = Rgb(r: 44, g: 36, b: 42)
            p.dark = Rgb(r: 42, g: 30, b: 34); p.eye = Rgb(r: 248, g: 196, b: 56)
        case .bunny:
            p.outline = Rgb(r: 112, g: 106, b: 132); p.body = Rgb(r: 244, g: 242, b: 250)
            p.light = Rgb(r: 255, g: 255, b: 255); p.shade = Rgb(r: 212, g: 206, b: 226)
            p.snout = Rgb(r: 255, g: 162, b: 192); p.ear = Rgb(r: 255, g: 158, b: 190)
            p.dark = Rgb(r: 156, g: 146, b: 174); p.eye = Rgb(r: 228, g: 58, b: 108)
        case .duck:
            p.outline = Rgb(r: 118, g: 82, b: 16); p.body = Rgb(r: 255, g: 220, b: 56)
            p.light = Rgb(r: 255, g: 244, b: 148); p.shade = Rgb(r: 234, g: 176, b: 28)
            p.snout = Rgb(r: 255, g: 124, b: 30); p.ear = Rgb(r: 255, g: 198, b: 44)
            p.dark = Rgb(r: 255, g: 120, b: 28)
        default:
            break
        }
        return p
    }

    static func drawChristmasTree(at origin: CGPoint, scale: Int, tick: Int) {
        let starBright = ((tick / 3) % 2) == 0
        let starCol = starBright ? Rgb(r: 255, g: 240, b: 118) : Rgb(r: 255, g: 198, b: 48)
        let s = CGFloat(scale)
        for row in 0..<treeArt.count {
            let line = Array(treeArt[row])
            for col in 0..<line.count {
                let ch = line[col]
                if ch == "." { continue }
                let colRgb: Rgb
                switch ch {
                case "X": colRgb = starCol
                case "G": colRgb = Rgb(r: 36, g: 168, b: 84)
                case "R": colRgb = (tick % 6 < 3) ? Rgb(r: 255, g: 76, b: 94) : Rgb(r: 255, g: 214, b: 72)
                case "B": colRgb = (tick % 6 >= 3) ? Rgb(r: 72, g: 198, b: 255) : Rgb(r: 255, g: 118, b: 196)
                case "Y": colRgb = Rgb(r: 255, g: 220, b: 84)
                case "D": colRgb = Rgb(r: 126, g: 74, b: 42)
                case "L": colRgb = Rgb(r: 236, g: 244, b: 255)
                default: continue
                }
                colRgb.nsColor().setFill()
                NSRect(x: origin.x + CGFloat(col) * s, y: origin.y + CGFloat(treeArt.count - 1 - row) * s, width: s, height: s).fill()
            }
        }
    }

    static func drawPet(_ pet: PigCharacter, at origin: CGPoint, scale: Int, mood: PigMood, tick: Int, isPetted: Bool, newYear: Bool) {
        let pal = palette(for: pet)
        let isCatOrDog = (pet == .ginger || pet == .tuxedo || pet == .corgi || pet == .husky || pet == .fox || pet == .bunny || pet == .duck)
        let frame = isCatOrDog ? catBody : (((tick / 2) % 2 == 0) ? bodyA : bodyB)
        let bob = (isPetted ? ((tick % 2) * 1) : 0)
        let s = CGFloat(scale)

        if pet == .family {
            drawSprite(bodyA, origin: CGPoint(x: origin.x, y: origin.y), scale: scale, pal: pal, flipOffset: 0, newYear: newYear)
            drawSprite(bodyB, origin: CGPoint(x: origin.x + 14 * s, y: origin.y), scale: max(1, scale - 1), pal: pal, flipOffset: 0, newYear: false)
        } else {
            drawSprite(frame, origin: CGPoint(x: origin.x, y: origin.y + CGFloat(bob)), scale: scale, pal: pal, flipOffset: 0, newYear: newYear)
        }

        if isPetted {
            let hx = origin.x + CGFloat(logicalWidth(for: pet) / 2) * s
            let hy = origin.y + CGFloat(logicalHeight + (tick % 3)) * s
            Rgb(r: 255, g: 92, b: 148).nsColor().setFill()
            NSRect(x: hx - s, y: hy, width: s * 2, height: s * 2).fill()
        }
    }

    private static func drawSprite(_ art: [String], origin: CGPoint, scale: Int, pal: PigPalette, flipOffset: Int, newYear: Bool) {
        let s = CGFloat(scale)
        for row in 0..<art.count {
            let chars = Array(art[row])
            for col in 0..<chars.count {
                let ch = chars[col]
                if ch == "." { continue }
                let rgb: Rgb
                switch ch {
                case "O": rgb = pal.outline
                case "B": rgb = pal.body
                case "L": rgb = pal.light
                case "D": rgb = pal.shade
                case "S": rgb = pal.snout
                case "E": rgb = pal.ear
                case "H": rgb = pal.dark
                case "W": rgb = Rgb(r: 248, g: 250, b: 255)
                case "N": rgb = pal.eye
                default: continue
                }
                rgb.nsColor().setFill()
                NSRect(x: origin.x + CGFloat(col + flipOffset) * s, y: origin.y + CGFloat(art.count - 1 - row) * s, width: s, height: s).fill()
            }
        }
        if newYear {
            Rgb(r: 224, g: 40, b: 56).nsColor().setFill()
            NSRect(x: origin.x + 5 * s, y: origin.y + CGFloat(art.count - 2) * s, width: 6 * s, height: 2 * s).fill()
            Rgb(r: 250, g: 252, b: 255).nsColor().setFill()
            NSRect(x: origin.x + 4 * s, y: origin.y + CGFloat(art.count - 3) * s, width: 8 * s, height: s).fill()
        }
    }
}
