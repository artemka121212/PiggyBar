import AppKit
import Foundation

final class PetStageView: NSView {
    var settings = AppSettings()
    var snap = TelemetrySnapshot()
    var animTick = 0
    var isPetted = false
    var onClick: (() -> Void)?

    override func draw(_ dirtyRect: NSRect) {
        super.draw(dirtyRect)
        let ny = settings.newYearMode
        let bgTop = ny ? NSColor(srgbRed: 0.05, green: 0.09, blue: 0.20, alpha: 1)
            : NSColor(srgbRed: 0.11, green: 0.13, blue: 0.21, alpha: 1)
        let bgBot = ny ? NSColor(srgbRed: 0.11, green: 0.18, blue: 0.32, alpha: 1)
            : NSColor(srgbRed: 0.15, green: 0.19, blue: 0.28, alpha: 1)

        let clip = NSBezierPath(roundedRect: bounds, xRadius: 10, yRadius: 10)
        clip.addClip()
        NSGradient(starting: bgTop, ending: bgBot)?.draw(in: bounds, angle: -90)

        // Ground strip
        let groundH: CGFloat = 14
        let grassCol = ny ? NSColor(srgbRed: 0.90, green: 0.95, blue: 1.0, alpha: 1)
            : NSColor(srgbRed: 0.19, green: 0.49, blue: 0.31, alpha: 1)
        grassCol.setFill()
        NSRect(x: 0, y: 0, width: bounds.width, height: groundH).fill()

        let mood = PixelPigs.computeMood(cpuPct: snap.cpuPct, gpuPct: snap.gpuPct, isPetted: isPetted)
        let scale = 3
        let pigX: CGFloat = ny ? 50 : 20
        let pigY: CGFloat = groundH - 3
        if ny {
            PixelPigs.drawChristmasTree(at: CGPoint(x: 10, y: pigY), scale: scale, tick: animTick)
        }
        PixelPigs.drawPet(settings.pig, at: CGPoint(x: pigX, y: pigY), scale: scale, mood: mood, tick: animTick, isPetted: isPetted, newYear: ny)

        let pigW = CGFloat(PixelPigs.logicalWidth(for: settings.pig) * scale)
        let bx = min(bounds.width - 190, pigX + pigW + 10)
        let bw = max(175, bounds.width - bx - 10)
        let bubbleRect = NSRect(x: bx, y: 16, width: bw, height: bounds.height - 26)
        NSColor(srgbRed: 0.06, green: 0.08, blue: 0.12, alpha: 0.85).setFill()
        NSBezierPath(roundedRect: bubbleRect, xRadius: 9, yRadius: 9).fill()
        NSColor(white: 1, alpha: isPetted ? 0.55 : 0.22).setStroke()
        let border = NSBezierPath(roundedRect: bubbleRect, xRadius: 9, yRadius: 9)
        border.lineWidth = 1
        border.stroke()

        let lp = Localization.get(settings.language)
        let quip = PixelPigs.statusQuip(settings.pig, mood: mood, snap: snap, newYear: ny, lp: lp, oinkCount: settings.oinkCount)
        let pStyle = NSMutableParagraphStyle()
        pStyle.alignment = .left
        pStyle.lineBreakMode = .byWordWrapping
        let attrs: [NSAttributedString.Key: Any] = [
            .font: NSFont.systemFont(ofSize: 11.5),
            .foregroundColor: NSColor.white,
            .paragraphStyle: pStyle
        ]
        (quip as NSString).draw(in: bubbleRect.insetBy(dx: 8, dy: 6), withAttributes: attrs)
    }

    override func mouseUp(with event: NSEvent) {
        onClick?()
    }
}

final class StudioWindowController: NSWindowController {
    private let settings: AppSettings
    private let onSettingsChanged: () -> Void
    private let onPetPig: () -> Void
    private let onQuit: () -> Void

    private var stageView: PetStageView!
    private var moodLabel: NSTextField!
    private var petBtn: NSButton!
    private var xmasBtn: NSButton!
    private var cpuLabel: NSTextField!
    private var ramLabel: NSTextField!
    private var gpuLabel: NSTextField!
    private var infoLabel: NSTextField!
    private var autoBtn: NSButton!
    private var tabView: NSTabView!
    private var styleGrid: NSView!
    private var dockTabContent: NSView!

    private var snap = TelemetrySnapshot()
    private var animTick = 0
    private var isPetted = false

    init(settings: AppSettings, onSettingsChanged: @escaping () -> Void, onPetPig: @escaping () -> Void, onQuit: @escaping () -> Void) {
        self.settings = settings
        self.onSettingsChanged = onSettingsChanged
        self.onPetPig = onPetPig
        self.onQuit = onQuit

        let panel = NSPanel(
            contentRect: NSRect(x: 0, y: 0, width: 440, height: 636),
            styleMask: [.titled, .closable, .nonactivatingPanel],
            backing: .buffered,
            defer: false
        )
        panel.title = "PiggyBar Studio"
        panel.isFloatingPanel = true
        panel.level = .floating
        panel.collectionBehavior = [.canJoinAllSpaces, .transient]
        panel.appearance = NSAppearance(named: .darkAqua)
        super.init(window: panel)
        buildUI()
    }

    required init?(coder: NSCoder) { fatalError() }

    private func t(_ ru: String, _ en: String) -> String {
        return settings.language == "ru" ? ru : en
    }

    private func buildUI() {
        guard let root = window?.contentView else { return }
        let W: CGFloat = 440
        let H: CGFloat = 636

        // Header
        let title = NSTextField(labelWithString: "PiggyBar")
        title.font = NSFont.systemFont(ofSize: 16, weight: .bold)
        title.frame = NSRect(x: 16, y: H - 36, width: 88, height: 24)
        root.addSubview(title)

        moodLabel = NSTextField(labelWithString: "CHILLING")
        moodLabel.font = NSFont.systemFont(ofSize: 10.5, weight: .bold)
        moodLabel.alignment = .center
        moodLabel.frame = NSRect(x: 108, y: H - 34, width: 100, height: 18)
        root.addSubview(moodLabel)

        xmasBtn = NSButton(title: "Xmas", target: self, action: #selector(toggleXmas))
        xmasBtn.bezelStyle = .rounded
        xmasBtn.frame = NSRect(x: W - 208, y: H - 37, width: 82, height: 24)
        root.addSubview(xmasBtn)

        petBtn = NSButton(title: "Pet (0)", target: self, action: #selector(petClicked))
        petBtn.bezelStyle = .rounded
        petBtn.frame = NSRect(x: W - 120, y: H - 37, width: 104, height: 24)
        root.addSubview(petBtn)

        // Pet Stage
        stageView = PetStageView(frame: NSRect(x: 16, y: H - 126, width: W - 32, height: 82))
        stageView.onClick = { [weak self] in self?.onPetPig() }
        root.addSubview(stageView)

        // Metric cards
        let cardW = (W - 32 - 16) / 3
        let cardY = H - 196
        cpuLabel = makeMetricCard(root, title: "CPU", frame: NSRect(x: 16, y: cardY, width: cardW, height: 62))
        ramLabel = makeMetricCard(root, title: "RAM", frame: NSRect(x: 16 + cardW + 8, y: cardY, width: cardW, height: 62))
        gpuLabel = makeMetricCard(root, title: "GPU", frame: NSRect(x: 16 + (cardW + 8) * 2, y: cardY, width: cardW, height: 62))

        infoLabel = NSTextField(labelWithString: "")
        infoLabel.font = NSFont.systemFont(ofSize: 11)
        infoLabel.textColor = .secondaryLabelColor
        infoLabel.frame = NSRect(x: 16, y: H - 222, width: W - 32, height: 18)
        root.addSubview(infoLabel)

        // Tabs
        tabView = NSTabView(frame: NSRect(x: 12, y: 46, width: W - 24, height: H - 274))
        let item0 = NSTabViewItem(identifier: "style")
        item0.label = t("Вид и Питомцы", "Style & Pets")
        styleGrid = NSView(frame: NSRect(x: 0, y: 0, width: W - 36, height: H - 310))
        item0.view = styleGrid

        let item1 = NSTabViewItem(identifier: "dock")
        item1.label = t("Меню и Dock", "Bar & macOS Dock")
        dockTabContent = NSView(frame: NSRect(x: 0, y: 0, width: W - 36, height: H - 310))
        item1.view = dockTabContent

        tabView.addTabViewItem(item0)
        tabView.addTabViewItem(item1)
        root.addSubview(tabView)

        rebuildStyleTab()
        rebuildDockTab()

        // Footer
        let fw = (W - 32 - 12) / 3
        let actBtn = NSButton(title: "Activity Monitor", target: self, action: #selector(openActivity))
        actBtn.bezelStyle = .rounded
        actBtn.frame = NSRect(x: 16, y: 12, width: fw, height: 26)
        root.addSubview(actBtn)

        autoBtn = NSButton(title: "Auto", target: self, action: #selector(toggleAutostart))
        autoBtn.bezelStyle = .rounded
        autoBtn.frame = NSRect(x: 16 + fw + 6, y: 12, width: fw, height: 26)
        root.addSubview(autoBtn)

        let quitBtn = NSButton(title: t("Выход", "Quit"), target: self, action: #selector(quitApp))
        quitBtn.bezelStyle = .rounded
        quitBtn.frame = NSRect(x: 16 + (fw + 6) * 2, y: 12, width: fw, height: 26)
        root.addSubview(quitBtn)
    }

    private func makeMetricCard(_ parent: NSView, title: String, frame: NSRect) -> NSTextField {
        let box = NSBox(frame: frame)
        box.boxType = .custom
        box.cornerRadius = 8
        box.borderColor = NSColor(white: 1, alpha: 0.12)
        box.fillColor = NSColor(white: 1, alpha: 0.05)

        let hdr = NSTextField(labelWithString: title)
        hdr.font = NSFont.systemFont(ofSize: 10.5, weight: .bold)
        hdr.textColor = .secondaryLabelColor
        hdr.frame = NSRect(x: 8, y: frame.height - 20, width: frame.width - 16, height: 14)
        box.addSubview(hdr)

        let val = NSTextField(labelWithString: "0%")
        val.font = NSFont.monospacedDigitSystemFont(ofSize: 16, weight: .bold)
        val.frame = NSRect(x: 8, y: 6, width: frame.width - 16, height: 30)
        box.addSubview(val)
        parent.addSubview(box)
        return val
    }

    func rebuildStyleTab() {
        styleGrid.subviews.forEach { $0.removeFromSuperview() }
        let lp = Localization.get(settings.language)
        let W = styleGrid.bounds.width
        var y = styleGrid.bounds.height - 20

        addHeader(styleGrid, lp.secStyle, y: y)
        y -= 25
        let sW = (W - 20) / 6
        for i in 0..<BarStyle.allCases.count {
            let col = i % 6
            let row = i / 6
            let btn = makeChip(lp.styleShort[i], active: settings.style.rawValue == i, frame: NSRect(x: 4 + CGFloat(col) * (sW + 3), y: y - CGFloat(row) * 26, width: sW, height: 23))
            btn.tag = i
            btn.target = self
            btn.action = #selector(selectStyle(_:))
            styleGrid.addSubview(btn)
        }
        y -= 54

        addHeader(styleGrid, lp.secTheme, y: y)
        y -= 25
        let tW = (W - 18) / 4
        for i in 0..<Themes.all.count {
            let col = i % 4
            let row = i / 4
            let btn = makeChip(lp.themeNames[i], active: settings.theme.rawValue == i, frame: NSRect(x: 4 + CGFloat(col) * (tW + 4), y: y - CGFloat(row) * 26, width: tW, height: 23))
            btn.tag = i
            btn.target = self
            btn.action = #selector(selectTheme(_:))
            styleGrid.addSubview(btn)
        }
        y -= 54

        addHeader(styleGrid, lp.secPets, y: y)
        y -= 25
        let pW = (W - 20) / 6
        for i in 0..<PigCharacter.allCases.count {
            let col = i % 6
            let row = i / 6
            let btn = makeChip(lp.petShort[i], active: settings.pig.rawValue == i, frame: NSRect(x: 4 + CGFloat(col) * (pW + 3), y: y - CGFloat(row) * 26, width: pW, height: 23))
            btn.tag = i
            btn.target = self
            btn.action = #selector(selectPet(_:))
            styleGrid.addSubview(btn)
        }
        y -= 54

        addHeader(styleGrid, lp.secLang, y: y)
        y -= 26
        for (i, pack) in Localization.all.enumerated() {
            let btn = makeChip(pack.nativeName, active: settings.language == pack.code, frame: NSRect(x: 4 + CGFloat(i) * 116, y: y, width: 110, height: 24))
            btn.tag = i
            btn.target = self
            btn.action = #selector(selectLang(_:))
            styleGrid.addSubview(btn)
        }
    }

    func rebuildDockTab() {
        dockTabContent.subviews.forEach { $0.removeFromSuperview() }
        let W = dockTabContent.bounds.width
        var y = dockTabContent.bounds.height - 20

        addHeader(dockTabContent, t("МОДУЛИ В СТРОКЕ МЕНЮ (КЛИК = ВКЛ/ВЫКЛ)", "MENU BAR MODULES (CLICK = ON/OFF)"), y: y)
        y -= 28
        let mods = AppSettings.allModuleIds
        let mW = (W - 20) / 6
        for (i, id) in mods.enumerated() {
            let col = i % 6
            let row = i / 6
            let btn = makeChip(id.uppercased(), active: settings.isModuleEnabled(id), frame: NSRect(x: 4 + CGFloat(col) * (mW + 3), y: y - CGFloat(row) * 28, width: mW, height: 24))
            btn.identifier = NSUserInterfaceItemIdentifier(id)
            btn.target = self
            btn.action = #selector(toggleModule(_:))
            dockTabContent.addSubview(btn)
        }
        y -= 62

        addHeader(dockTabContent, t("ПОЛОЖЕНИЕ И ПОВЕДЕНИЕ MACOS DOCK", "MACOS DOCK POSITION & BEHAVIOR"), y: y)
        y -= 28
        let ds = MacDockManager.readState()
        let dW = (W - 16) / 3
        let orients: [(String, String)] = [("left", t("Слева", "Left")), ("bottom", t("Снизу", "Bottom")), ("right", t("Справа", "Right"))]
        for (i, item) in orients.enumerated() {
            let btn = makeChip(item.1, active: ds.orientation == item.0, frame: NSRect(x: 4 + CGFloat(i) * (dW + 4), y: y, width: dW, height: 25))
            btn.identifier = NSUserInterfaceItemIdentifier(item.0)
            btn.target = self
            btn.action = #selector(setDockOrient(_:))
            dockTabContent.addSubview(btn)
        }
        y -= 32

        let halfW = (W - 12) / 2
        let ahBtn = makeChip(t("Автоскрытие Dock", "Auto-Hide Dock"), active: ds.autohide, frame: NSRect(x: 4, y: y, width: halfW, height: 25))
        ahBtn.target = self; ahBtn.action = #selector(toggleDockAutohide)
        dockTabContent.addSubview(ahBtn)

        let zdBtn = makeChip(t("Без задержки скрытия", "Zero Auto-Hide Delay"), active: ds.zeroDelay, frame: NSRect(x: 8 + halfW, y: y, width: halfW, height: 25))
        zdBtn.target = self; zdBtn.action = #selector(toggleDockDelay)
        dockTabContent.addSubview(zdBtn)
        y -= 30

        let magBtn = makeChip(t("Увеличение иконок", "Magnification"), active: ds.magnification, frame: NSRect(x: 4, y: y, width: halfW, height: 25))
        magBtn.target = self; magBtn.action = #selector(toggleDockMag)
        dockTabContent.addSubview(magBtn)

        let hidBtn = makeChip(t("Тусклые скрытые", "Dim Hidden Apps"), active: ds.showHidden, frame: NSRect(x: 8 + halfW, y: y, width: halfW, height: 25))
        hidBtn.target = self; hidBtn.action = #selector(toggleDockHidden)
        dockTabContent.addSubview(hidBtn)
        y -= 34

        let rstBk = makeChip(t("Вернуть бэкап Dock", "Restore Dock Backup"), active: false, frame: NSRect(x: 4, y: y, width: halfW, height: 25))
        rstBk.target = self; rstBk.action = #selector(restoreDock)
        dockTabContent.addSubview(rstBk)

        let kDock = makeChip(t("Перезапуск Dock", "Restart Dock"), active: false, frame: NSRect(x: 8 + halfW, y: y, width: halfW, height: 25))
        kDock.target = self; kDock.action = #selector(restartDock)
        dockTabContent.addSubview(kDock)
    }

    private func addHeader(_ parent: NSView, _ text: String, y: CGFloat) {
        let lbl = NSTextField(labelWithString: text)
        lbl.font = NSFont.systemFont(ofSize: 10.5, weight: .bold)
        lbl.textColor = .secondaryLabelColor
        lbl.frame = NSRect(x: 4, y: y, width: parent.bounds.width - 8, height: 16)
        parent.addSubview(lbl)
    }

    private func makeChip(_ title: String, active: Bool, frame: NSRect) -> NSButton {
        let btn = NSButton(title: (active ? "● " : "") + title, target: nil, action: nil)
        btn.bezelStyle = .rounded
        btn.font = NSFont.systemFont(ofSize: 11, weight: active ? .semibold : .regular)
        btn.frame = frame
        return btn
    }

    func updateState(snap: TelemetrySnapshot, animTick: Int, isPetted: Bool) {
        self.snap = snap
        self.animTick = animTick
        self.isPetted = isPetted

        guard let win = window, win.isVisible else { return }
        let lp = Localization.get(settings.language)
        let mood = PixelPigs.computeMood(cpuPct: snap.cpuPct, gpuPct: snap.gpuPct, isPetted: isPetted)
        moodLabel.stringValue = PixelPigs.moodLabel(mood, lp: lp)
        xmasBtn.title = (settings.newYearMode ? "* " : "") + lp.btnXmas
        petBtn.title = String(format: lp.btnPetFmt, settings.oinkCount)
        autoBtn.title = MacDockManager.isAutostartEnabled() ? t("Авто: ВКЛ", "Auto: ON") : t("Авто: ВЫКЛ", "Auto: OFF")

        let cpuTempStr = snap.cpuTempC > 0 ? String(format: " · %.0f°C", snap.cpuTempC) : ""
        let gpuTempStr = snap.gpuTempC > 0 ? String(format: " · %.0f°C", snap.gpuTempC) : ""
        cpuLabel.stringValue = String(format: "%.0f%%%@\n%@", snap.cpuPct, cpuTempStr, snap.cpuModel)
        ramLabel.stringValue = String(format: "%.0f%%\n%.1f / %.0fG", snap.ramPct, snap.ramUsedGb, snap.ramTotalGb)
        gpuLabel.stringValue = String(format: "%.0f%%%@\n%@", snap.gpuPct, gpuTempStr, snap.gpuModel)

        var infoParts: [String] = []
        if snap.diskFreeGb >= 0 { infoParts.append(String(format: "Disk: %.0fG free", snap.diskFreeGb)) }
        for d in snap.devices.prefix(2) {
            infoParts.append("\(d.name): \(d.percent)%")
        }
        infoLabel.stringValue = infoParts.isEmpty ? "macOS native telemetry active" : infoParts.joined(separator: "  ·  ")

        stageView.settings = settings
        stageView.snap = snap
        stageView.animTick = animTick
        stageView.isPetted = isPetted
        stageView.needsDisplay = true
    }

    func showNear(anchor: NSRect?, tab: Int? = nil) {
        if let tab = tab, tab >= 0, tab < 2 { tabView.selectTabViewItem(at: tab) }
        guard let win = window else { return }
        if let anchor = anchor, let screen = NSScreen.main {
            let x = min(screen.visibleFrame.maxX - win.frame.width - 8, max(screen.visibleFrame.minX + 8, anchor.midX - win.frame.width / 2))
            let y = anchor.minY - win.frame.height - 8
            win.setFrameOrigin(NSPoint(x: x, y: max(screen.visibleFrame.minY + 8, y)))
        } else {
            win.center()
        }
        win.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        updateState(snap: snap, animTick: animTick, isPetted: isPetted)
    }

    @objc private func toggleXmas() { settings.newYearMode.toggle(); settings.save(); onSettingsChanged() }
    @objc private func petClicked() { onPetPig() }
    @objc private func openActivity() { MacSystemControls.openActivityMonitor() }
    @objc private func toggleAutostart() {
        let next = !MacDockManager.isAutostartEnabled()
        MacDockManager.setAutostart(next, executablePath: Bundle.main.executablePath ?? ProcessInfo.processInfo.arguments[0])
        updateState(snap: snap, animTick: animTick, isPetted: isPetted)
    }
    @objc private func quitApp() { onQuit() }

    @objc private func selectStyle(_ sender: NSButton) {
        if let st = BarStyle(rawValue: sender.tag) { settings.style = st; settings.save(); rebuildStyleTab(); onSettingsChanged() }
    }
    @objc private func selectTheme(_ sender: NSButton) {
        if let th = ColorTheme(rawValue: sender.tag) { settings.theme = th; settings.save(); rebuildStyleTab(); onSettingsChanged() }
    }
    @objc private func selectPet(_ sender: NSButton) {
        if let p = PigCharacter(rawValue: sender.tag) { settings.pig = p; settings.save(); rebuildStyleTab(); onSettingsChanged() }
    }
    @objc private func selectLang(_ sender: NSButton) {
        if sender.tag >= 0 && sender.tag < Localization.all.count {
            settings.language = Localization.all[sender.tag].code
            settings.save()
            rebuildStyleTab()
            rebuildDockTab()
            onSettingsChanged()
        }
    }
    @objc private func toggleModule(_ sender: NSButton) {
        guard let id = sender.identifier?.rawValue else { return }
        settings.setModuleEnabled(id, !settings.isModuleEnabled(id))
        settings.save()
        rebuildDockTab()
        onSettingsChanged()
    }
    @objc private func setDockOrient(_ sender: NSButton) {
        guard let val = sender.identifier?.rawValue else { return }
        MacDockManager.setOrientation(val)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in self?.rebuildDockTab() }
    }
    @objc private func toggleDockAutohide() {
        MacDockManager.setAutohide(!MacDockManager.readState().autohide)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in self?.rebuildDockTab() }
    }
    @objc private func toggleDockDelay() {
        MacDockManager.setZeroDelay(!MacDockManager.readState().zeroDelay)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in self?.rebuildDockTab() }
    }
    @objc private func toggleDockMag() {
        MacDockManager.setMagnification(!MacDockManager.readState().magnification)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in self?.rebuildDockTab() }
    }
    @objc private func toggleDockHidden() {
        MacDockManager.setShowHidden(!MacDockManager.readState().showHidden)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in self?.rebuildDockTab() }
    }
    @objc private func restoreDock() { _ = MacDockManager.restoreLastBackup(); DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in self?.rebuildDockTab() } }
    @objc private func restartDock() { MacDockManager.restartDock() }
}
