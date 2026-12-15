import AppKit
import Foundation

final class QuickControlsController: NSViewController {
    private let settings: AppSettings
    private let telemetry: MacTelemetryService
    private let onChanged: () -> Void

    private var volSlider: NSSlider!
    private var volLabel: NSTextField!
    private var muteBtn: NSButton!
    private var micBtn: NSButton!
    private var brightSlider: NSSlider!
    private var brightLabel: NSTextField!
    private var mouseSlider: NSSlider!
    private var mouseLabel: NSTextField!
    private var statusField: NSTextField!

    init(settings: AppSettings, telemetry: MacTelemetryService, onChanged: @escaping () -> Void) {
        self.settings = settings
        self.telemetry = telemetry
        self.onChanged = onChanged
        super.init(nibName: nil, bundle: nil)
    }

    required init?(coder: NSCoder) { fatalError() }

    private func t(_ ru: String, _ en: String) -> String {
        return settings.language == "ru" ? ru : en
    }

    override func loadView() {
        let container = NSVisualEffectView(frame: NSRect(x: 0, y: 0, width: 340, height: 318))
        container.material = .popover
        container.state = .active
        container.blendingMode = .behindWindow

        let title = NSTextField(labelWithString: t("Быстрое управление", "Quick Controls"))
        title.font = NSFont.systemFont(ofSize: 13.5, weight: .semibold)
        title.frame = NSRect(x: 16, y: 284, width: 220, height: 22)
        container.addSubview(title)

        let settingsBtn = NSButton(title: "⚙", target: self, action: #selector(openSoundSettings))
        settingsBtn.bezelStyle = .rounded
        settingsBtn.frame = NSRect(x: 286, y: 282, width: 38, height: 24)
        container.addSubview(settingsBtn)

        // Quick action row
        muteBtn = makeTileButton(title: t("Звук", "Mute"), frame: NSRect(x: 16, y: 238, width: 96, height: 32), action: #selector(toggleMute))
        micBtn = makeTileButton(title: t("Микрофон", "Mic"), frame: NSRect(x: 122, y: 238, width: 96, height: 32), action: #selector(toggleMic))
        let btBtn = makeTileButton(title: "Bluetooth", frame: NSRect(x: 228, y: 238, width: 96, height: 32), action: #selector(openBluetooth))
        container.addSubview(muteBtn)
        container.addSubview(micBtn)
        container.addSubview(btBtn)

        // Volume slider
        addSliderHeader(container, title: t("Громкость", "Volume"), y: 204, valueLabel: &volLabel)
        volSlider = NSSlider(value: 50, minValue: 0, maxValue: 100, target: self, action: #selector(volChanged(_:)))
        volSlider.frame = NSRect(x: 16, y: 182, width: 308, height: 20)
        container.addSubview(volSlider)

        // Brightness slider
        addSliderHeader(container, title: t("Яркость экрана", "Display Brightness"), y: 150, valueLabel: &brightLabel)
        brightSlider = NSSlider(value: 70, minValue: 0, maxValue: 100, target: self, action: #selector(brightChanged(_:)))
        brightSlider.frame = NSRect(x: 16, y: 128, width: 308, height: 20)
        container.addSubview(brightSlider)

        // Mouse speed slider
        addSliderHeader(container, title: t("Скорость мыши", "Mouse Speed"), y: 96, valueLabel: &mouseLabel)
        mouseSlider = NSSlider(value: 10, minValue: 1, maxValue: 20, target: self, action: #selector(mouseChanged(_:)))
        mouseSlider.frame = NSRect(x: 16, y: 74, width: 308, height: 20)
        container.addSubview(mouseSlider)

        statusField = NSTextField(labelWithString: "")
        statusField.font = NSFont.systemFont(ofSize: 11)
        statusField.textColor = .secondaryLabelColor
        statusField.frame = NSRect(x: 16, y: 46, width: 308, height: 18)
        container.addSubview(statusField)

        // Bottom shortcuts
        let b1 = makeTileButton(title: t("Экран", "Display"), frame: NSRect(x: 16, y: 12, width: 72, height: 26), action: #selector(openDisplay))
        let b2 = makeTileButton(title: t("Мышь", "Mouse"), frame: NSRect(x: 94, y: 12, width: 72, height: 26), action: #selector(openMouse))
        let b3 = makeTileButton(title: t("Батарея", "Battery"), frame: NSRect(x: 172, y: 12, width: 72, height: 26), action: #selector(openBattery))
        let b4 = makeTileButton(title: "Activity", frame: NSRect(x: 250, y: 12, width: 74, height: 26), action: #selector(openActivity))
        container.addSubview(b1)
        container.addSubview(b2)
        container.addSubview(b3)
        container.addSubview(b4)

        view = container
    }

    override func viewWillAppear() {
        super.viewWillAppear()
        refreshValues()
    }

    func refreshValues() {
        let snap = telemetry.getSnapshot()
        volSlider.integerValue = max(0, snap.volumePct)
        volLabel.stringValue = snap.volumeMuted ? "MUTE" : "\(max(0, snap.volumePct))%"
        muteBtn.title = snap.volumeMuted ? t("Звук: ВЫКЛ", "Audio: MUTE") : t("Звук: ВКЛ", "Audio: ON")

        let mic = MacSystemControls.readMicStatus()
        micBtn.isEnabled = mic.available
        micBtn.title = !mic.available ? t("Нет микр.", "No Mic") : (mic.muted ? t("Микр: ВЫКЛ", "Mic: MUTE") : t("Микр: ВКЛ", "Mic: ON"))

        let br = MacSystemControls.readBrightness()
        brightSlider.isEnabled = br.supported
        brightSlider.integerValue = br.supported ? br.percent : 0
        brightLabel.stringValue = br.supported ? "\(br.percent)%" : "N/A"

        let ms = MacSystemControls.readMouseSpeed()
        mouseSlider.integerValue = ms
        mouseLabel.stringValue = "\(ms)/20"

        var parts: [String] = []
        if snap.hasBattery { parts.append("Mac: \(snap.batteryPct)%") }
        for d in snap.devices.prefix(2) {
            parts.append("\(d.kind): \(d.percent)%")
        }
        statusField.stringValue = parts.isEmpty ? t("Периферия не найдена", "No peripherals detected") : parts.joined(separator: "  |  ")
    }

    private func addSliderHeader(_ parent: NSView, title: String, y: CGFloat, valueLabel: inout NSTextField!) {
        let lbl = NSTextField(labelWithString: title)
        lbl.font = NSFont.systemFont(ofSize: 11.5, weight: .medium)
        lbl.frame = NSRect(x: 16, y: y, width: 220, height: 18)
        parent.addSubview(lbl)

        let val = NSTextField(labelWithString: "")
        val.alignment = .right
        val.font = NSFont.monospacedDigitSystemFont(ofSize: 11.5, weight: .semibold)
        val.frame = NSRect(x: 244, y: y, width: 80, height: 18)
        parent.addSubview(val)
        valueLabel = val
    }

    private func makeTileButton(title: String, frame: NSRect, action: Selector) -> NSButton {
        let b = NSButton(title: title, target: self, action: action)
        b.bezelStyle = .rounded
        b.font = NSFont.systemFont(ofSize: 11, weight: .medium)
        b.frame = frame
        return b
    }

    @objc private func volChanged(_ sender: NSSlider) {
        let v = sender.integerValue
        telemetry.setVolume(v)
        volLabel.stringValue = "\(v)%"
        onChanged()
    }

    @objc private func brightChanged(_ sender: NSSlider) {
        let v = sender.integerValue
        MacSystemControls.setBrightness(v)
        brightLabel.stringValue = "\(v)%"
    }

    @objc private func mouseChanged(_ sender: NSSlider) {
        let v = sender.integerValue
        MacSystemControls.setMouseSpeed(v)
        mouseLabel.stringValue = "\(v)/20"
    }

    @objc private func toggleMute() {
        telemetry.toggleMute()
        refreshValues()
        onChanged()
    }

    @objc private func toggleMic() {
        MacSystemControls.toggleMicMute()
        refreshValues()
    }

    @objc private func openSoundSettings() { MacSystemControls.openSystemSettings("x-apple.systempreferences:com.apple.Sound-Settings.extension") }
    @objc private func openBluetooth() { MacSystemControls.openSystemSettings("x-apple.systempreferences:com.apple.BluetoothSettings") }
    @objc private func openDisplay() { MacSystemControls.openSystemSettings("x-apple.systempreferences:com.apple.Displays-Settings.extension") }
    @objc private func openMouse() { MacSystemControls.openSystemSettings("x-apple.systempreferences:com.apple.Mouse-Settings.extension") }
    @objc private func openBattery() { MacSystemControls.openSystemSettings("x-apple.systempreferences:com.apple.Battery-Settings.extension") }
    @objc private func openActivity() { MacSystemControls.openActivityMonitor() }
}
