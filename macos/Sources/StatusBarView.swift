import AppKit
import Foundation

final class StatusBarView: NSView {
    private var settings = AppSettings()
    private var snap = TelemetrySnapshot()
    private var animTick = 0
    private var isPetted = false

    private var petRanges: [NSRange] = []
    private var volRange: NSRange = NSRange(location: 0, length: 0)
    private var stdRightRanges: [(range: NSRange, kind: String)] = []
    private var piggyMenuRanges: [NSRange] = []

    var onPetClicked: (() -> Void)?
    var onMetricsClicked: (() -> Void)?
    var onVolumeClicked: (() -> Void)?
    var onVolumeScrolled: ((Int) -> Void)?
    var onPiggyRightClicked: ((NSPoint) -> Void)?
    var onStandardRightClicked: ((String, NSRect) -> Void)?

    override var isFlipped: Bool { return false }

    func update(settings: AppSettings, snap: TelemetrySnapshot, animTick: Int, isPetted: Bool) -> CGFloat {
        self.settings = settings
        self.snap = snap
        self.animTick = animTick
        self.isPetted = isPetted

        let w = computeTotalWidth()
        if abs(frame.width - w) > 0.5 || abs(frame.height - 22.0) > 0.5 {
            frame = NSRect(x: 0, y: 0, width: w, height: 22)
        }
        needsDisplay = true
        return w
    }

    private func computeTotalWidth() -> CGFloat {
        let gap = CGFloat(max(3, min(20, settings.moduleGap)))
        var total: CGFloat = 10
        let mods = visibleModules()
        for (i, item) in mods.enumerated() {
            if i > 0 { total += gap }
            total += item.width
        }
        return max(44, total)
    }

    private struct ModItem {
        let id: String
        let width: CGFloat
    }

    private func visibleModules() -> [ModItem] {
        var list: [ModItem] = []
        let metricW: CGFloat = (settings.style == .speedo) ? 40 : 38
        for id in settings.getOrderedModules() {
            switch id {
            case "tree":
                if settings.newYearMode { list.append(ModItem(id: id, width: 16)) }
            case "pet":
                if settings.showPig {
                    let pw: CGFloat = settings.pig == .family ? 30 : 22
                    list.append(ModItem(id: id, width: pw))
                }
            case "cpu", "ram", "gpu":
                if settings.isModuleEnabled(id) { list.append(ModItem(id: id, width: metricW)) }
            case "temp":
                if settings.showTemps && (snap.cpuTempC > 0 || snap.gpuTempC > 0) {
                    list.append(ModItem(id: id, width: 32))
                }
            case "net":
                if settings.showNet { list.append(ModItem(id: id, width: 42)) }
            case "ping":
                if settings.showPing { list.append(ModItem(id: id, width: 34)) }
            case "vpn":
                if settings.showVpn { list.append(ModItem(id: id, width: 32)) }
            case "devices":
                if settings.showDevices && !snap.devices.isEmpty {
                    let count = min(2, snap.devices.count)
                    list.append(ModItem(id: id, width: CGFloat(count * 38 + max(0, count - 1) * 4)))
                }
            case "battery":
                if settings.showBattery && snap.hasBattery && snap.batteryPct >= 0 {
                    list.append(ModItem(id: id, width: 38))
                }
            case "volume":
                if settings.showVolume && snap.hasAudio && snap.volumePct >= 0 {
                    list.append(ModItem(id: id, width: 38))
                }
            default:
                break
            }
        }
        return list
    }

    private var isDarkMenuBar: Bool {
        let match = effectiveAppearance.bestMatch(from: [.darkAqua, .aqua])
        return match == .darkAqua
    }

    override func draw(_ dirtyRect: NSRect) {
        super.draw(dirtyRect)
        petRanges.removeAll()
        volRange = NSRange(location: 0, length: 0)
        stdRightRanges.removeAll()
        piggyMenuRanges.removeAll()

        let pal = Themes.get(settings.theme)
        let dark = isDarkMenuBar
        let fg: NSColor = dark ? .white : NSColor(srgbRed: 0.08, green: 0.10, blue: 0.14, alpha: 1)
        let subFg: NSColor = dark ? NSColor(white: 1, alpha: 0.65) : NSColor(white: 0, alpha: 0.60)
        let H = bounds.height

        let mods = visibleModules()
        let gap = CGFloat(max(3, min(20, settings.moduleGap)))
        var curX: CGFloat = 5
        let mood = PixelPigs.computeMood(cpuPct: snap.cpuPct, gpuPct: snap.gpuPct, isPetted: isPetted)

        for (i, item) in mods.enumerated() {
            if i > 0 { curX += gap }
            let x = curX
            let w = item.width
            let rStart = max(0, Int(x) - 3)
            let rLen = Int(w) + 6

            switch item.id {
            case "tree":
                PixelPigs.drawChristmasTree(at: CGPoint(x: x + 1, y: 4), scale: 1, tick: animTick)
                petRanges.append(NSRange(location: rStart, length: rLen))
                piggyMenuRanges.append(NSRange(location: i == 0 ? 0 : rStart, length: rLen + (i == 0 ? rStart : 0)))
            case "pet":
                PixelPigs.drawPet(settings.pig, at: CGPoint(x: x + 1, y: 4), scale: 1, mood: mood, tick: animTick, isPetted: isPetted, newYear: settings.newYearMode)
                petRanges.append(NSRange(location: rStart, length: rLen))
                piggyMenuRanges.append(NSRange(location: i == 0 ? 0 : rStart, length: rLen + (i == 0 ? rStart : 0)))
            case "cpu":
                drawMetric(x: x, w: w, h: H, label: "CPU", pct: snap.cpuPct, hist: snap.cpuHistory, color: pal.cpu, subFg: subFg, fg: fg, pal: pal)
                piggyMenuRanges.append(NSRange(location: i == 0 ? 0 : rStart, length: rLen + (i == 0 ? rStart : 0)))
            case "ram":
                drawMetric(x: x, w: w, h: H, label: "RAM", pct: snap.ramPct, hist: snap.ramHistory, color: pal.ram, subFg: subFg, fg: fg, pal: pal)
                piggyMenuRanges.append(NSRange(location: i == 0 ? 0 : rStart, length: rLen + (i == 0 ? rStart : 0)))
            case "gpu":
                drawMetric(x: x, w: w, h: H, label: "GPU", pct: snap.gpuPct, hist: snap.gpuHistory, color: pal.gpu, subFg: subFg, fg: fg, pal: pal)
                piggyMenuRanges.append(NSRange(location: i == 0 ? 0 : rStart, length: rLen + (i == 0 ? rStart : 0)))
            case "temp":
                if snap.cpuTempC > 0 && snap.gpuTempC > 0 {
                    drawTextPair(
                        x: x, w: w, h: H,
                        top: String(format: "C %.0f°", snap.cpuTempC),
                        bottom: String(format: "G %.0f°", snap.gpuTempC),
                        topCol: snap.cpuTempC >= 80 ? pal.hot : (snap.cpuTempC >= 64 ? pal.warn : pal.cpu),
                        botCol: snap.gpuTempC >= 76 ? pal.hot : (snap.gpuTempC >= 60 ? pal.warn : pal.gpu)
                    )
                } else {
                    let t = max(snap.cpuTempC, snap.gpuTempC)
                    let lbl = snap.cpuTempC > 0 ? "CPU" : "GPU"
                    drawTextPair(x: x, w: w, h: H, top: lbl, bottom: t > 0 ? String(format: "%.0f°", t) : "--", topCol: subFg, botCol: t >= 78 ? pal.hot : pal.warn)
                }
                piggyMenuRanges.append(NSRange(location: rStart, length: rLen))
            case "net":
                let spd = MacTelemetryService.formatSpeed(snap.netDownBps + snap.netUpBps)
                drawTextPair(x: x, w: w, h: H, top: "NET", bottom: spd, topCol: subFg, botCol: pal.net)
                piggyMenuRanges.append(NSRange(location: rStart, length: rLen))
            case "ping":
                let pStr = snap.pingMs >= 0 ? "\(snap.pingMs)ms" : "--"
                let pCol = snap.pingMs < 0 ? subFg : (snap.pingMs <= 50 ? pal.vpn : (snap.pingMs <= 110 ? pal.warn : pal.hot))
                drawTextPair(x: x, w: w, h: H, top: "PING", bottom: pStr, topCol: subFg, botCol: pCol)
                piggyMenuRanges.append(NSRange(location: rStart, length: rLen))
            case "vpn":
                let badgeRect = NSRect(x: x, y: 3, width: w, height: H - 6)
                let col = snap.vpnUp ? pal.vpn : subFg
                col.withAlphaComponent(snap.vpnUp ? 0.22 : 0.10).setFill()
                NSBezierPath(roundedRect: badgeRect, xRadius: 4, yRadius: 4).fill()
                let txt = snap.vpnUp ? (snap.vpnCountry.isEmpty ? "VPN" : snap.vpnCountry) : "OFF"
                drawCentered(txt, rect: badgeRect, size: 9, weight: .bold, color: col)
                piggyMenuRanges.append(NSRange(location: rStart, length: rLen))
            case "devices":
                var dx = x
                for idx in 0..<min(2, snap.devices.count) {
                    let d = snap.devices[idx]
                    let dw: CGFloat = 38
                    let prefix = d.kind == "Mouse" ? "M" : (d.kind == "Keyboard" ? "K" : (d.kind == "Headset" ? "H" : "D"))
                    let pctStr = d.percent >= 0 ? "\(d.percent)%" : "?"
                    let col: NSColor = d.percent >= 0 && d.percent <= 20 ? pal.hot : (d.percent <= 30 ? pal.warn : pal.ram)
                    drawTextPair(x: dx, w: dw, h: H, top: prefix, bottom: pctStr, topCol: subFg, botCol: col)
                    stdRightRanges.append((NSRange(location: Int(dx) - 2, length: Int(dw) + 4), "dev:\(d.kind)"))
                    dx += dw + 4
                }
            case "battery":
                let bCol: NSColor = snap.batteryCharging ? pal.net : (snap.batteryPct <= 20 ? pal.hot : (snap.batteryPct <= 30 ? pal.warn : pal.vpn))
                drawTextPair(x: x, w: w, h: H, top: snap.batteryCharging ? "CHG" : "BAT", bottom: "\(snap.batteryPct)%", topCol: subFg, botCol: bCol)
                stdRightRanges.append((NSRange(location: rStart, length: rLen), "battery"))
            case "volume":
                let vCol = snap.volumeMuted ? pal.hot : pal.vol
                let txt = snap.volumeMuted ? "MUTE" : "\(snap.volumePct)%"
                drawTextPair(x: x, w: w, h: H, top: "VOL", bottom: txt, topCol: subFg, botCol: vCol)
                volRange = NSRange(location: rStart, length: rLen)
                stdRightRanges.append((NSRange(location: rStart, length: rLen), "volume"))
            default:
                break
            }
            curX += w
        }
    }

    private func drawTextPair(x: CGFloat, w: CGFloat, h: CGFloat, top: String, bottom: String, topCol: NSColor, botCol: NSColor) {
        drawCentered(top, rect: NSRect(x: x, y: h - 10, width: w, height: 9), size: 7.5, weight: .bold, color: topCol)
        drawCentered(bottom, rect: NSRect(x: x, y: 1, width: w, height: 11), size: 9.5, weight: .semibold, color: botCol)
    }

    private func drawMetric(x: CGFloat, w: CGFloat, h: CGFloat, label: String, pct: Float, hist: [Float], color: NSColor, subFg: NSColor, fg: NSColor, pal: ThemePalette) {
        let clamped = max(0, min(100, pct))
        let style = settings.style
        if style == .digits {
            drawTextPair(x: x, w: w, h: h, top: label, bottom: String(format: "%.0f%%", clamped), topCol: subFg, botCol: color)
            return
        }

        drawCentered(label, rect: NSRect(x: x, y: h - 9, width: w, height: 8), size: 7.2, weight: .bold, color: subFg)
        let vizRect = NSRect(x: x + 2, y: 2, width: w - 4, height: 10)

        switch style {
        case .bars:
            NSColor.gray.withAlphaComponent(0.25).setFill()
            NSBezierPath(roundedRect: NSRect(x: vizRect.minX, y: 4, width: vizRect.width, height: 5), xRadius: 2, yRadius: 2).fill()
            color.setFill()
            let fw = max(2, vizRect.width * CGFloat(clamped) / 100.0)
            NSBezierPath(roundedRect: NSRect(x: vizRect.minX, y: 4, width: fw, height: 5), xRadius: 2, yRadius: 2).fill()
        case .speedo, .gauge:
            let cx = vizRect.midX
            let cy: CGFloat = 2
            let r: CGFloat = 8.5
            let bgPath = NSBezierPath()
            bgPath.appendArc(withCenter: NSPoint(x: cx, y: cy), radius: r, startAngle: 0, endAngle: 180, clockwise: false)
            NSColor.gray.withAlphaComponent(0.30).setStroke()
            bgPath.lineWidth = 2.2
            bgPath.stroke()

            let endAngle = 180.0 - (Double(clamped) / 100.0) * 180.0
            let fgPath = NSBezierPath()
            fgPath.appendArc(withCenter: NSPoint(x: cx, y: cy), radius: r, startAngle: 180, endAngle: CGFloat(endAngle), clockwise: true)
            color.setStroke()
            fgPath.lineWidth = 2.2
            fgPath.stroke()

            if style == .speedo {
                let rad = CGFloat(endAngle * .pi / 180.0)
                let needle = NSBezierPath()
                needle.move(to: NSPoint(x: cx, y: cy))
                needle.line(to: NSPoint(x: cx + cos(rad) * (r - 1.5), y: cy + sin(rad) * (r - 1.5)))
                fg.setStroke()
                needle.lineWidth = 1.2
                needle.stroke()
            }
        case .rings:
            let cx = vizRect.midX
            let cy = vizRect.midY
            let r: CGFloat = 4.6
            let bg = NSBezierPath()
            bg.appendArc(withCenter: NSPoint(x: cx, y: cy), radius: r, startAngle: 0, endAngle: 360)
            NSColor.gray.withAlphaComponent(0.28).setStroke()
            bg.lineWidth = 1.8
            bg.stroke()

            let endA = 90.0 - (Double(clamped) / 100.0) * 360.0
            let arc = NSBezierPath()
            arc.appendArc(withCenter: NSPoint(x: cx, y: cy), radius: r, startAngle: 90, endAngle: CGFloat(endA), clockwise: true)
            color.setStroke()
            arc.lineWidth = 1.8
            arc.stroke()
        case .led, .matrix, .pixel:
            let cols = 6
            let lit = Int(round(Double(clamped) / 100.0 * Double(cols)))
            let cellW = (vizRect.width - CGFloat(cols - 1) * 1.5) / CGFloat(cols)
            for c in 0..<cols {
                let bx = vizRect.minX + CGFloat(c) * (cellW + 1.5)
                let col = c < lit ? (c >= 4 ? pal.hot : (c >= 3 ? pal.warn : color)) : NSColor.gray.withAlphaComponent(0.22)
                col.setFill()
                NSRect(x: bx, y: 3, width: cellW, height: 6).fill()
            }
        default: // wave, dual, pulse
            let path = NSBezierPath()
            let count = min(12, hist.count)
            let start = hist.count - count
            for idx in 0..<count {
                let px = vizRect.minX + CGFloat(idx) * vizRect.width / CGFloat(max(1, count - 1))
                let py = vizRect.minY + CGFloat(max(4, min(100, hist[start + idx])) / 100.0) * vizRect.height
                if idx == 0 { path.move(to: NSPoint(x: px, y: py)) }
                else { path.line(to: NSPoint(x: px, y: py)) }
            }
            color.setStroke()
            path.lineWidth = 1.4
            path.stroke()
        }
    }

    private func drawCentered(_ text: String, rect: NSRect, size: CGFloat, weight: NSFont.Weight, color: NSColor) {
        let pStyle = NSMutableParagraphStyle()
        pStyle.alignment = .center
        pStyle.lineBreakMode = .byTruncatingTail
        let attrs: [NSAttributedString.Key: Any] = [
            .font: NSFont.monospacedDigitSystemFont(ofSize: size, weight: weight),
            .foregroundColor: color,
            .paragraphStyle: pStyle
        ]
        (text as NSString).draw(in: rect, withAttributes: attrs)
    }

    override func mouseUp(with event: NSEvent) {
        let pt = convert(event.locationInWindow, from: nil)
        let x = Int(pt.x)
        if event.modifierFlags.contains(.control) {
            handleRightClick(x: x, event: event)
            return
        }
        if petRanges.contains(where: { NSLocationInRange(x, $0) }) {
            onPetClicked?()
        } else if NSLocationInRange(x, volRange) {
            onVolumeClicked?()
        } else {
            onMetricsClicked?()
        }
    }

    override func rightMouseUp(with event: NSEvent) {
        let pt = convert(event.locationInWindow, from: nil)
        handleRightClick(x: Int(pt.x), event: event)
    }

    override func otherMouseUp(with event: NSEvent) {
        onMetricsClicked?()
    }

    override func scrollWheel(with event: NSEvent) {
        if volRange.length > 0 && abs(event.scrollingDeltaY) > 0.1 {
            onVolumeScrolled?(event.scrollingDeltaY > 0 ? 4 : -4)
        }
    }

    private func handleRightClick(x: Int, event: NSEvent) {
        for item in stdRightRanges {
            if NSLocationInRange(x, item.range) {
                let rect = NSRect(x: CGFloat(item.range.location), y: 0, width: CGFloat(item.range.length), height: bounds.height)
                onStandardRightClicked?(item.kind, rect)
                return
            }
        }
        for r in piggyMenuRanges {
            if NSLocationInRange(x, r) {
                onPiggyRightClicked?(event.locationInWindow)
                return
            }
        }
        onPiggyRightClicked?(event.locationInWindow)
    }
}
