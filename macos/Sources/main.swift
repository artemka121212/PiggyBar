import AppKit
import Foundation

final class AppDelegate: NSObject, NSApplicationDelegate {
    private let settings = AppSettings.load()
    private let telemetry = MacTelemetryService()
    private var statusItem: NSStatusItem!
    private var barView: StatusBarView!
    private var studio: StudioWindowController!
    private var quickPopover: NSPopover!
    private var quickController: QuickControlsController!

    private var animTimer: Timer?
    private var updateTimer: Timer?
    private let updater = MacUpdateChecker()
    private var animTick = 0
    private var petTicksRemaining = 0

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)

        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        barView = StatusBarView(frame: NSRect(x: 0, y: 0, width: 180, height: 22))
        barView.autoresizingMask = [.height]
        statusItem.button?.addSubview(barView)

        studio = StudioWindowController(
            settings: settings,
            onSettingsChanged: { [weak self] in self?.renderFrame() },
            onPetPig: { [weak self] in self?.petThePig() },
            onQuit: { NSApp.terminate(nil) }
        )

        quickController = QuickControlsController(settings: settings, telemetry: telemetry) { [weak self] in
            self?.renderFrame()
        }
        quickPopover = NSPopover()
        quickPopover.behavior = .transient
        quickPopover.contentViewController = quickController

        barView.onPetClicked = { [weak self] in self?.petThePig() }
        barView.onMetricsClicked = { [weak self] in self?.toggleStudio() }
        barView.onVolumeClicked = { [weak self] in
            self?.telemetry.toggleMute()
            self?.renderFrame()
        }
        barView.onVolumeScrolled = { [weak self] delta in
            self?.telemetry.adjustVolume(delta)
            self?.renderFrame()
        }
        barView.onPiggyRightClicked = { [weak self] pt in self?.showPiggyMenu(at: pt) }
        barView.onStandardRightClicked = { [weak self] _, rect in self?.showQuickControls(at: rect) }

        renderFrame()

        animTimer = Timer.scheduledTimer(withTimeInterval: 0.16, repeats: true) { [weak self] _ in
            guard let self = self else { return }
            self.animTick += 1
            if self.petTicksRemaining > 0 { self.petTicksRemaining -= 1 }
            self.renderFrame()
        }

        // Gentle startup update check (12s after launch, max once per 24h)
        DispatchQueue.main.asyncAfter(deadline: .now() + 12.0) { [weak self] in
            guard let self = self else { return }
            self.updater.checkIfDue(settings: self.settings)
        }
        updateTimer = Timer.scheduledTimer(withTimeInterval: 3600.0, repeats: true) { [weak self] _ in
            guard let self = self else { return }
            self.updater.checkIfDue(settings: self.settings)
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        animTimer?.invalidate()
        updateTimer?.invalidate()
        telemetry.stop()
    }

    private func petThePig() {
        petTicksRemaining = 26
        settings.oinkCount += 1
        settings.save()
        renderFrame()
    }

    private func toggleStudio() {
        if let win = studio.window, win.isVisible {
            win.orderOut(nil)
            return
        }
        if quickPopover.isShown { quickPopover.performClose(nil) }
        let anchor = statusItem.button?.window?.frame
        studio.showNear(anchor: anchor)
    }

    private func showQuickControls(at localRect: NSRect) {
        if quickPopover.isShown {
            quickPopover.performClose(nil)
            return
        }
        quickController.refreshValues()
        quickPopover.show(relativeTo: localRect, of: barView, preferredEdge: .minY)
    }

    private func showPiggyMenu(at windowPt: NSPoint) {
        if quickPopover.isShown { quickPopover.performClose(nil) }
        let lp = Localization.get(settings.language)
        let ru = settings.language == "ru"
        let menu = NSMenu()

        menu.addItem(withTitle: ru ? "Открыть PiggyBar Studio" : "Open PiggyBar Studio", action: #selector(menuOpenStudio), keyEquivalent: "")
        menu.addItem(withTitle: ru ? "Погладить питомца!" : "Pet Companion!", action: #selector(menuPet), keyEquivalent: "")
        menu.addItem(withTitle: ru ? "Обновить устройства" : "Refresh Peripherals", action: #selector(menuRefresh), keyEquivalent: "")

        let xmas = NSMenuItem(title: lp.btnXmas, action: #selector(menuToggleXmas), keyEquivalent: "")
        xmas.state = settings.newYearMode ? .on : .off
        menu.addItem(xmas)
        menu.addItem(NSMenuItem.separator())

        let styleSub = NSMenu()
        for i in 0..<BarStyle.allCases.count {
            let it = NSMenuItem(title: lp.styleShort[i], action: #selector(menuSelectStyle(_:)), keyEquivalent: "")
            it.tag = i
            it.state = (settings.style.rawValue == i) ? .on : .off
            styleSub.addItem(it)
        }
        let styleItem = NSMenuItem(title: ru ? "Стиль графиков" : "Chart Style", action: nil, keyEquivalent: "")
        menu.setSubmenu(styleSub, for: styleItem)
        menu.addItem(styleItem)

        let themeSub = NSMenu()
        for i in 0..<Themes.all.count {
            let it = NSMenuItem(title: lp.themeNames[i], action: #selector(menuSelectTheme(_:)), keyEquivalent: "")
            it.tag = i
            it.state = (settings.theme.rawValue == i) ? .on : .off
            themeSub.addItem(it)
        }
        let themeItem = NSMenuItem(title: ru ? "Цветовая гамма" : "Color Scheme", action: nil, keyEquivalent: "")
        menu.setSubmenu(themeSub, for: themeItem)
        menu.addItem(themeItem)

        let petSub = NSMenu()
        for i in 0..<PigCharacter.allCases.count {
            let it = NSMenuItem(title: lp.petShort[i], action: #selector(menuSelectPet(_:)), keyEquivalent: "")
            it.tag = i
            it.state = (settings.pig.rawValue == i) ? .on : .off
            petSub.addItem(it)
        }
        let petItem = NSMenuItem(title: ru ? "Питомец" : "Pet Crew", action: nil, keyEquivalent: "")
        menu.setSubmenu(petSub, for: petItem)
        menu.addItem(petItem)

        menu.addItem(NSMenuItem.separator())
        menu.addItem(withTitle: ru ? "Проверить обновления..." : "Check for Updates...", action: #selector(menuCheckUpdates), keyEquivalent: "")
        let autoUpd = NSMenuItem(title: ru ? "Автопроверка обновлений" : "Auto-Check Updates", action: #selector(menuToggleAutoUpdates), keyEquivalent: "")
        autoUpd.state = settings.autoCheckUpdates ? .on : .off
        menu.addItem(autoUpd)
        menu.addItem(NSMenuItem.separator())
        menu.addItem(withTitle: "Activity Monitor", action: #selector(menuActivity), keyEquivalent: "")
        menu.addItem(withTitle: lp.btnQuit, action: #selector(menuQuit), keyEquivalent: "q")

        for it in menu.items { it.target = self }
        for it in styleSub.items { it.target = self }
        for it in themeSub.items { it.target = self }
        for it in petSub.items { it.target = self }

        let localPt = barView.convert(windowPt, from: nil)
        menu.popUp(positioning: nil, at: NSPoint(x: localPt.x, y: 0), in: barView)
    }

    private func renderFrame() {
        let snap = telemetry.getSnapshot()
        let petted = petTicksRemaining > 0
        let w = barView.update(settings: settings, snap: snap, animTick: animTick, isPetted: petted)
        if abs(statusItem.length - w) > 0.5 {
            statusItem.length = w
        }
        studio.updateState(snap: snap, animTick: animTick, isPetted: petted)
    }

    @objc private func menuOpenStudio() { toggleStudio() }
    @objc private func menuPet() { petThePig() }
    @objc private func menuRefresh() { telemetry.requestDevicesRefresh() }
    @objc private func menuToggleXmas() { settings.newYearMode.toggle(); settings.save(); studio.rebuildStyleTab(); renderFrame() }
    @objc private func menuSelectStyle(_ s: NSMenuItem) { if let st = BarStyle(rawValue: s.tag) { settings.style = st; settings.save(); studio.rebuildStyleTab(); renderFrame() } }
    @objc private func menuSelectTheme(_ s: NSMenuItem) { if let th = ColorTheme(rawValue: s.tag) { settings.theme = th; settings.save(); studio.rebuildStyleTab(); renderFrame() } }
    @objc private func menuSelectPet(_ s: NSMenuItem) { if let p = PigCharacter(rawValue: s.tag) { settings.pig = p; settings.save(); studio.rebuildStyleTab(); renderFrame() } }
    @objc private func menuCheckUpdates() { updater.check(settings: settings, manual: true) }
    @objc private func menuToggleAutoUpdates() { settings.autoCheckUpdates.toggle(); settings.save() }
    @objc private func menuActivity() { MacSystemControls.openActivityMonitor() }
    @objc private func menuQuit() { NSApp.terminate(nil) }
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.run()
