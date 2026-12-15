import AppKit
import AudioToolbox
import CoreAudio
import Darwin
import Foundation
import IOKit.graphics

enum MacSystemControls {
    typealias GetBrightnessFn = @convention(c) (CGDirectDisplayID, UnsafeMutablePointer<Float>) -> Int32
    typealias SetBrightnessFn = @convention(c) (CGDirectDisplayID, Float) -> Int32

    private static var dsHandle: UnsafeMutableRawPointer? = {
        dlopen("/System/Library/PrivateFrameworks/DisplayServices.framework/DisplayServices", RTLD_LAZY)
    }()

    private static let dsGetBrightness: GetBrightnessFn? = {
        guard let h = dsHandle, let sym = dlsym(h, "DisplayServicesGetBrightness") else { return nil }
        return unsafeBitCast(sym, to: GetBrightnessFn.self)
    }()

    private static let dsSetBrightness: SetBrightnessFn? = {
        guard let h = dsHandle, let sym = dlsym(h, "DisplayServicesSetBrightness") else { return nil }
        return unsafeBitCast(sym, to: SetBrightnessFn.self)
    }()

    private static func defaultAudioDevice(input: Bool) -> AudioDeviceID {
        var dev = kAudioObjectUnknown
        var size = UInt32(MemoryLayout<AudioDeviceID>.size)
        var addr = AudioObjectPropertyAddress(
            mSelector: input ? kAudioHardwarePropertyDefaultInputDevice : kAudioHardwarePropertyDefaultOutputDevice,
            mScope: kAudioObjectPropertyScopeGlobal,
            mElement: kAudioObjectPropertyElementMain
        )
        let status = AudioObjectGetPropertyData(AudioObjectID(kAudioObjectSystemObject), &addr, 0, nil, &size, &dev)
        return status == noErr ? dev : kAudioObjectUnknown
    }

    static func readVolume() -> (available: Bool, percent: Int, muted: Bool) {
        let dev = defaultAudioDevice(input: false)
        guard dev != kAudioObjectUnknown else { return (false, -1, false) }

        var vol: Float32 = 0
        var size = UInt32(MemoryLayout<Float32>.size)
        var volAddr = AudioObjectPropertyAddress(
            mSelector: kAudioHardwareServiceDeviceProperty_VirtualMainVolume,
            mScope: kAudioDevicePropertyScopeOutput,
            mElement: kAudioObjectPropertyElementMain
        )
        let okVol = AudioObjectGetPropertyData(dev, &volAddr, 0, nil, &size, &vol) == noErr

        var mutedVal: UInt32 = 0
        var mSize = UInt32(MemoryLayout<UInt32>.size)
        var muteAddr = AudioObjectPropertyAddress(
            mSelector: kAudioDevicePropertyMute,
            mScope: kAudioDevicePropertyScopeOutput,
            mElement: kAudioObjectPropertyElementMain
        )
        _ = AudioObjectGetPropertyData(dev, &muteAddr, 0, nil, &mSize, &mutedVal)

        guard okVol else { return (false, -1, mutedVal != 0) }
        return (true, Int(round(max(0, min(1, vol)) * 100)), mutedVal != 0)
    }

    static func setVolume(_ percent: Int) {
        let dev = defaultAudioDevice(input: false)
        guard dev != kAudioObjectUnknown else { return }
        let clamped = max(0, min(100, percent))
        var vol = Float32(clamped) / 100.0
        let size = UInt32(MemoryLayout<Float32>.size)
        var volAddr = AudioObjectPropertyAddress(
            mSelector: kAudioHardwareServiceDeviceProperty_VirtualMainVolume,
            mScope: kAudioDevicePropertyScopeOutput,
            mElement: kAudioObjectPropertyElementMain
        )
        _ = AudioObjectSetPropertyData(dev, &volAddr, 0, nil, size, &vol)

        if clamped > 0 {
            var unmute: UInt32 = 0
            var muteAddr = AudioObjectPropertyAddress(
                mSelector: kAudioDevicePropertyMute,
                mScope: kAudioDevicePropertyScopeOutput,
                mElement: kAudioObjectPropertyElementMain
            )
            _ = AudioObjectSetPropertyData(dev, &muteAddr, 0, nil, UInt32(MemoryLayout<UInt32>.size), &unmute)
        }
    }

    static func adjustVolume(_ delta: Int) {
        let cur = readVolume()
        guard cur.available else { return }
        setVolume(cur.percent + delta)
    }

    static func toggleMute() {
        let dev = defaultAudioDevice(input: false)
        guard dev != kAudioObjectUnknown else { return }
        var mutedVal: UInt32 = 0
        var mSize = UInt32(MemoryLayout<UInt32>.size)
        var muteAddr = AudioObjectPropertyAddress(
            mSelector: kAudioDevicePropertyMute,
            mScope: kAudioDevicePropertyScopeOutput,
            mElement: kAudioObjectPropertyElementMain
        )
        if AudioObjectGetPropertyData(dev, &muteAddr, 0, nil, &mSize, &mutedVal) == noErr {
            var next: UInt32 = mutedVal == 0 ? 1 : 0
            _ = AudioObjectSetPropertyData(dev, &muteAddr, 0, nil, mSize, &next)
        }
    }

    static func readMicStatus() -> (available: Bool, muted: Bool) {
        let dev = defaultAudioDevice(input: true)
        guard dev != kAudioObjectUnknown else { return (false, false) }
        var mutedVal: UInt32 = 0
        var mSize = UInt32(MemoryLayout<UInt32>.size)
        var muteAddr = AudioObjectPropertyAddress(
            mSelector: kAudioDevicePropertyMute,
            mScope: kAudioDevicePropertyScopeInput,
            mElement: kAudioObjectPropertyElementMain
        )
        if AudioObjectGetPropertyData(dev, &muteAddr, 0, nil, &mSize, &mutedVal) == noErr {
            return (true, mutedVal != 0)
        }
        return (false, false)
    }

    static func toggleMicMute() {
        let dev = defaultAudioDevice(input: true)
        guard dev != kAudioObjectUnknown else { return }
        var mutedVal: UInt32 = 0
        var mSize = UInt32(MemoryLayout<UInt32>.size)
        var muteAddr = AudioObjectPropertyAddress(
            mSelector: kAudioDevicePropertyMute,
            mScope: kAudioDevicePropertyScopeInput,
            mElement: kAudioObjectPropertyElementMain
        )
        if AudioObjectGetPropertyData(dev, &muteAddr, 0, nil, &mSize, &mutedVal) == noErr {
            var next: UInt32 = mutedVal == 0 ? 1 : 0
            _ = AudioObjectSetPropertyData(dev, &muteAddr, 0, nil, mSize, &next)
        }
    }

    static func readBrightness() -> (supported: Bool, percent: Int) {
        if let fn = dsGetBrightness {
            var b: Float = 0
            if fn(CGMainDisplayID(), &b) == 0 {
                return (true, Int(round(max(0, min(1, b)) * 100)))
            }
        }
        var iter: io_iterator_t = 0
        if IOServiceGetMatchingServices(0, IOServiceMatching("IODisplayConnect"), &iter) == KERN_SUCCESS {
            defer { IOObjectRelease(iter) }
            while case let svc = IOIteratorNext(iter), svc != 0 {
                defer { IOObjectRelease(svc) }
                var b: Float = 0
                if IODisplayGetFloatParameter(svc, 0, kIODisplayBrightnessKey as CFString, &b) == kIOReturnSuccess {
                    return (true, Int(round(max(0, min(1, b)) * 100)))
                }
            }
        }
        return (false, -1)
    }

    static func setBrightness(_ percent: Int) {
        let val = Float(max(0, min(100, percent))) / 100.0
        if let fn = dsSetBrightness {
            if fn(CGMainDisplayID(), val) == 0 { return }
        }
        var iter: io_iterator_t = 0
        if IOServiceGetMatchingServices(0, IOServiceMatching("IODisplayConnect"), &iter) == KERN_SUCCESS {
            defer { IOObjectRelease(iter) }
            while case let svc = IOIteratorNext(iter), svc != 0 {
                defer { IOObjectRelease(svc) }
                if IODisplaySetFloatParameter(svc, 0, kIODisplayBrightnessKey as CFString, val) == kIOReturnSuccess {
                    return
                }
            }
        }
    }

    static func readMouseSpeed() -> Int {
        if let v = CFPreferencesCopyAppValue("com.apple.mouse.scaling" as CFString, kCFPreferencesAnyApplication) as? NSNumber {
            let d = v.doubleValue
            if d >= 0 && d <= 3.5 {
                return max(1, min(20, Int(round((d / 3.0) * 19.0)) + 1))
            }
        }
        return 10
    }

    static func setMouseSpeed(_ speed: Int) {
        let clamped = max(1, min(20, speed))
        let scaling = Double(clamped - 1) / 19.0 * 3.0
        runProcess("/usr/bin/defaults", ["write", "-g", "com.apple.mouse.scaling", "-float", String(format: "%.2f", scaling)])
    }

    static func openSystemSettings(_ paneUrl: String) {
        if let url = URL(string: paneUrl) {
            NSWorkspace.shared.open(url)
        }
    }

    static func openActivityMonitor() {
        NSWorkspace.shared.open(URL(fileURLWithPath: "/System/Applications/Utilities/Activity Monitor.app"))
    }

    static func runProcess(_ path: String, _ args: [String]) {
        DispatchQueue.global(qos: .utility).async {
            let p = Process()
            p.executableURL = URL(fileURLWithPath: path)
            p.arguments = args
            p.standardOutput = Pipe()
            p.standardError = Pipe()
            try? p.run()
            p.waitUntilExit()
        }
    }
}

struct DockState {
    var orientation: String = "bottom"
    var autohide: Bool = false
    var zeroDelay: Bool = false
    var magnification: Bool = false
    var showHidden: Bool = false
    var minimizeScale: Bool = false
}

enum MacDockManager {
    private static let domain = "com.apple.dock"
    private static let agentLabel = "com.piggybar.agent"

    private static var agentPlistURL: URL {
        return FileManager.default.homeDirectoryForCurrentUser
            .appendingPathComponent("Library/LaunchAgents/\(agentLabel).plist")
    }

    private static var backupDirURL: URL {
        return FileManager.default.homeDirectoryForCurrentUser
            .appendingPathComponent("Library/Application Support/PiggyBar/backups")
    }

    static func readState() -> DockState {
        var s = DockState()
        guard let d = UserDefaults(suiteName: domain) else { return s }
        if let orient = d.string(forKey: "orientation") { s.orientation = orient }
        s.autohide = d.bool(forKey: "autohide")
        if d.object(forKey: "autohide-delay") != nil {
            s.zeroDelay = d.float(forKey: "autohide-delay") <= 0.01
        }
        s.magnification = d.bool(forKey: "magnification")
        s.showHidden = d.bool(forKey: "showhidden")
        s.minimizeScale = (d.string(forKey: "mineffect") == "scale")
        return s
    }

    static func ensureBackupOnce() {
        let src = FileManager.default.homeDirectoryForCurrentUser
            .appendingPathComponent("Library/Preferences/com.apple.dock.plist")
        guard FileManager.default.fileExists(atPath: src.path) else { return }
        try? FileManager.default.createDirectory(at: backupDirURL, withIntermediateDirectories: true)
        let existing = (try? FileManager.default.contentsOfDirectory(atPath: backupDirURL.path)) ?? []
        if !existing.isEmpty { return }
        let df = DateFormatter()
        df.dateFormat = "yyyyMMdd_HHmmss"
        let dst = backupDirURL.appendingPathComponent("com.apple.dock_\(df.string(from: Date())).plist")
        try? FileManager.default.copyItem(at: src, to: dst)
    }

    static func setOrientation(_ val: String) {
        ensureBackupOnce()
        runDefaultsAndRestart(["write", domain, "orientation", "-string", val])
    }

    static func setAutohide(_ on: Bool) {
        ensureBackupOnce()
        runDefaultsAndRestart(["write", domain, "autohide", "-bool", on ? "true" : "false"])
    }

    static func setZeroDelay(_ on: Bool) {
        ensureBackupOnce()
        if on {
            runDefaultsAndRestart(["write", domain, "autohide-delay", "-float", "0"])
        } else {
            runDefaultsAndRestart(["delete", domain, "autohide-delay"])
        }
    }

    static func setMagnification(_ on: Bool) {
        ensureBackupOnce()
        runDefaultsAndRestart(["write", domain, "magnification", "-bool", on ? "true" : "false"])
    }

    static func setShowHidden(_ on: Bool) {
        ensureBackupOnce()
        runDefaultsAndRestart(["write", domain, "showhidden", "-bool", on ? "true" : "false"])
    }

    static func setMinimizeScale(_ scale: Bool) {
        ensureBackupOnce()
        runDefaultsAndRestart(["write", domain, "mineffect", "-string", scale ? "scale" : "genie"])
    }

    static func restartDock() {
        MacSystemControls.runProcess("/usr/bin/killall", ["Dock"])
    }

    static func restoreLastBackup() -> Bool {
        guard let files = try? FileManager.default.contentsOfDirectory(atPath: backupDirURL.path),
              let latest = files.filter({ $0.hasSuffix(".plist") }).sorted().last else {
            return false
        }
        let bk = backupDirURL.appendingPathComponent(latest)
        let p = Process()
        p.executableURL = URL(fileURLWithPath: "/usr/bin/defaults")
        p.arguments = ["import", domain, bk.path]
        try? p.run()
        p.waitUntilExit()
        restartDock()
        return p.terminationStatus == 0
    }

    private static func runDefaultsAndRestart(_ args: [String]) {
        DispatchQueue.global(qos: .userInitiated).async {
            let p = Process()
            p.executableURL = URL(fileURLWithPath: "/usr/bin/defaults")
            p.arguments = args
            p.standardOutput = Pipe()
            p.standardError = Pipe()
            try? p.run()
            p.waitUntilExit()
            let k = Process()
            k.executableURL = URL(fileURLWithPath: "/usr/bin/killall")
            k.arguments = ["Dock"]
            try? k.run()
        }
    }

    static func isAutostartEnabled() -> Bool {
        return FileManager.default.fileExists(atPath: agentPlistURL.path)
    }

    static func setAutostart(_ enable: Bool, executablePath: String) {
        if enable {
            try? FileManager.default.createDirectory(at: agentPlistURL.deletingLastPathComponent(), withIntermediateDirectories: true)
            let plist = """
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
                <key>Label</key>
                <string>\(agentLabel)</string>
                <key>ProgramArguments</key>
                <array>
                    <string>\(executablePath)</string>
                </array>
                <key>RunAtLoad</key>
                <true/>
            </dict>
            </plist>
            """
            try? plist.write(to: agentPlistURL, atomically: true, encoding: .utf8)
        } else {
            try? FileManager.default.removeItem(at: agentPlistURL)
        }
    }
}
