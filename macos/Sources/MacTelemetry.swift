import CoreWLAN
import Darwin
import Foundation
import IOKit
import IOKit.ps

final class MacTelemetryService {
    private let lock = NSLock()
    private var running = true
    private var workerThread: Thread?

    private let historyLen = 24
    private var cpuHist: [Float] = Array(repeating: 0, count: 24)
    private var ramHist: [Float] = Array(repeating: 0, count: 24)
    private var gpuHist: [Float] = Array(repeating: 0, count: 24)
    private var netHist: [Float] = Array(repeating: 0, count: 24)
    private var histHead = 0

    private var prevCpuTicks: [UInt64] = []
    private var prevRxBytes: UInt64 = 0
    private var prevTxBytes: UInt64 = 0
    private var prevNetTime: Date?

    private var snap = TelemetrySnapshot()
    private var pingTick = 0
    private var devTick = 30
    private var forceDevRefresh = true
    private var lastVpnUp = false
    private var geoBusy = false

    init() {
        snap.cpuModel = detectCpuModel()
        snap.gpuModel = detectGpuModel()
        let ram = sampleRam()
        for i in 0..<historyLen {
            ramHist[i] = ram
        }
        snap.ramPct = ram
        sampleAudio()
        sampleBattery()
        sampleNetwork()

        let t = Thread { [weak self] in self?.workerLoop() }
        t.name = "PiggyBarMacTelemetry"
        t.start()
        workerThread = t
    }

    func stop() {
        running = false
    }

    func requestDevicesRefresh() {
        forceDevRefresh = true
    }

    func getSnapshot() -> TelemetrySnapshot {
        lock.lock()
        defer { lock.unlock() }
        var copy = snap
        copy.cpuHistory = orderedHistory(cpuHist)
        copy.ramHistory = orderedHistory(ramHist)
        copy.gpuHistory = orderedHistory(gpuHist)
        copy.netHistory = orderedHistory(netHist)
        return copy
    }

    func toggleMute() {
        MacSystemControls.toggleMute()
        sampleAudio()
    }

    func setVolume(_ pct: Int) {
        MacSystemControls.setVolume(pct)
        sampleAudio()
    }

    func adjustVolume(_ delta: Int) {
        MacSystemControls.adjustVolume(delta)
        sampleAudio()
    }

    private func orderedHistory(_ buf: [Float]) -> [Float] {
        var out = [Float](repeating: 0, count: historyLen)
        for i in 0..<historyLen {
            out[i] = buf[(histHead + i) % historyLen]
        }
        return out
    }

    private func workerLoop() {
        samplePing()
        while running {
            autoreleasepool {
                let cpu = sampleCpu()
                let ram = sampleRam()
                let gpu = sampleGpu()
                sampleNetwork()
                sampleBattery()
                sampleAudio()
                let diskGb = sampleDiskFreeGb()

                pingTick += 1
                if pingTick >= 5 {
                    pingTick = 0
                    samplePing()
                }

                devTick += 1
                if forceDevRefresh || devTick >= 20 {
                    forceDevRefresh = false
                    devTick = 0
                    samplePeripherals()
                }

                updateVpnCountryIfNeeded()

                let totalBps = snap.netDownBps + snap.netUpBps
                let netNorm: Float = totalBps <= 1024 ? 0 : Float(min(100.0, log10(totalBps / 1024.0) * 23.0))

                lock.lock()
                snap.cpuPct = cpu
                snap.ramPct = ram
                snap.gpuPct = gpu
                snap.diskFreeGb = diskGb
                cpuHist[histHead] = cpu
                ramHist[histHead] = ram
                gpuHist[histHead] = gpu
                netHist[histHead] = netNorm
                histHead = (histHead + 1) % historyLen
                lock.unlock()
            }
            Thread.sleep(forTimeInterval: 1.0)
        }
    }

    private func detectCpuModel() -> String {
        var size = 0
        sysctlbyname("machdep.cpu.brand_string", nil, &size, nil, 0)
        if size > 0 {
            var buf = [CChar](repeating: 0, count: size)
            if sysctlbyname("machdep.cpu.brand_string", &buf, &size, nil, 0) == 0 {
                var s = String(cString: buf)
                s = s.replacingOccurrences(of: "Apple ", with: "")
                    .replacingOccurrences(of: "Intel(R) Core(TM) ", with: "")
                if s.count > 18 { s = String(s.prefix(18)) }
                if !s.isEmpty { return s }
            }
        }
        return "Apple Silicon"
    }

    private func detectGpuModel() -> String {
        let matching = IOServiceMatching("IOAccelerator")
        var iter: io_iterator_t = 0
        guard IOServiceGetMatchingServices(0, matching, &iter) == KERN_SUCCESS else { return "Apple GPU" }
        defer { IOObjectRelease(iter) }
        while case let service = IOIteratorNext(iter), service != 0 {
            defer { IOObjectRelease(service) }
            if let prop = IORegistryEntryCreateCFProperty(service, "model" as CFString, kCFAllocatorDefault, 0)?.takeRetainedValue() {
                if let str = prop as? String, !str.isEmpty {
                    return str.count > 18 ? String(str.prefix(18)) : str
                }
                if let data = prop as? Data, let str = String(data: data, encoding: .utf8)?.trimmingCharacters(in: .controlCharacters), !str.isEmpty {
                    return str.count > 18 ? String(str.prefix(18)) : str
                }
            }
        }
        return "Apple GPU"
    }

    private func sampleCpu() -> Float {
        var numCPUs: natural_t = 0
        var cpuInfo: processor_info_array_t?
        var numCpuInfo: mach_msg_type_number_t = 0
        let kr = host_processor_info(mach_host_self(), PROCESSOR_CPU_LOAD_INFO, &numCPUs, &cpuInfo, &numCpuInfo)
        guard kr == KERN_SUCCESS, let info = cpuInfo else { return snap.cpuPct }
        defer {
            let byteSize = vm_size_t(numCpuInfo) * vm_size_t(MemoryLayout<integer_t>.stride)
            vm_deallocate(mach_task_self_, vm_address_t(bitPattern: info), byteSize)
        }

        var user: UInt64 = 0
        var sys: UInt64 = 0
        var idle: UInt64 = 0
        var nice: UInt64 = 0
        for i in 0..<Int(numCPUs) {
            let base = i * Int(CPU_STATE_MAX)
            user &+= UInt64(UInt32(bitPattern: info[base + Int(CPU_STATE_USER)]))
            sys &+= UInt64(UInt32(bitPattern: info[base + Int(CPU_STATE_SYSTEM)]))
            idle &+= UInt64(UInt32(bitPattern: info[base + Int(CPU_STATE_IDLE)]))
            nice &+= UInt64(UInt32(bitPattern: info[base + Int(CPU_STATE_NICE)]))
        }
        let cur = [user, sys, idle, nice]
        defer { prevCpuTicks = cur }
        guard prevCpuTicks.count == 4 else { return 0 }

        let du = cur[0] &- prevCpuTicks[0]
        let ds = cur[1] &- prevCpuTicks[1]
        let di = cur[2] &- prevCpuTicks[2]
        let dn = cur[3] &- prevCpuTicks[3]
        let total = du &+ ds &+ di &+ dn
        guard total > 0 else { return 0 }
        let busy = du &+ ds &+ dn
        return Float(min(100.0, max(0.0, Double(busy) * 100.0 / Double(total))))
    }

    private func sampleRam() -> Float {
        let totalBytes = ProcessInfo.processInfo.physicalMemory
        var vmStats = vm_statistics64()
        var count = mach_msg_type_number_t(MemoryLayout<vm_statistics64_data_t>.stride / MemoryLayout<integer_t>.stride)
        let kr = withUnsafeMutablePointer(to: &vmStats) { ptr in
            ptr.withMemoryRebound(to: integer_t.self, capacity: Int(count)) { intPtr in
                host_statistics64(mach_host_self(), HOST_VM_INFO64, intPtr, &count)
            }
        }
        guard kr == KERN_SUCCESS, totalBytes > 0 else { return 0 }
        let pageSize = UInt64(vm_kernel_page_size)
        let usedBytes = (UInt64(vmStats.active_count) + UInt64(vmStats.wire_count) + UInt64(vmStats.compressor_page_count)) * pageSize
        let totalGb = Float(Double(totalBytes) / 1_073_741_824.0)
        let usedGb = Float(Double(usedBytes) / 1_073_741_824.0)
        let pct = Float(min(100.0, max(0.0, Double(usedBytes) * 100.0 / Double(totalBytes))))

        lock.lock()
        snap.ramTotalGb = totalGb
        snap.ramUsedGb = usedGb
        lock.unlock()
        return pct
    }

    private func sampleGpu() -> Float {
        let matching = IOServiceMatching("IOAccelerator")
        var iter: io_iterator_t = 0
        guard IOServiceGetMatchingServices(0, matching, &iter) == KERN_SUCCESS else { return 0 }
        defer { IOObjectRelease(iter) }

        var bestPct: Float = 0
        while case let service = IOIteratorNext(iter), service != 0 {
            defer { IOObjectRelease(service) }
            guard let props = IORegistryEntryCreateCFProperty(service, "PerformanceStatistics" as CFString, kCFAllocatorDefault, 0)?.takeRetainedValue() as? [String: Any] else {
                continue
            }
            for key in ["Device Utilization %", "GPU Activity(%)", "Renderer Utilization %"] {
                if let n = props[key] as? NSNumber {
                    bestPct = max(bestPct, min(100, max(0, n.floatValue)))
                    break
                }
            }
        }
        return bestPct
    }

    private func sampleBattery() {
        var present = false
        var pct = -1
        var charging = false
        var minsLeft = -1

        if let blob = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(),
           let list = IOPSCopyPowerSourcesList(blob)?.takeRetainedValue() as? [CFTypeRef] {
            for ps in list {
                guard let desc = IOPSGetPowerSourceDescription(blob, ps)?.takeUnretainedValue() as? [String: Any] else { continue }
                let type = desc[kIOPSTypeKey] as? String ?? ""
                if type != kIOPSInternalBatteryType && !type.isEmpty { continue }
                if let cur = desc[kIOPSCurrentCapacityKey] as? Int,
                   let maxCap = desc[kIOPSMaxCapacityKey] as? Int, maxCap > 0 {
                    present = true
                    pct = min(100, max(0, Int(round(Double(cur) * 100.0 / Double(maxCap)))))
                    let state = desc[kIOPSPowerSourceStateKey] as? String ?? ""
                    charging = (desc[kIOPSIsChargingKey] as? Bool ?? false) || state == kIOPSACPowerValue
                    if !charging, let tte = desc[kIOPSTimeToEmptyKey] as? Int, tte > 0 {
                        minsLeft = tte
                    }
                    break
                }
            }
        }

        lock.lock()
        snap.hasBattery = present
        snap.batteryPct = pct
        snap.batteryCharging = charging
        snap.batteryMinutesLeft = minsLeft
        lock.unlock()
    }

    private func sampleAudio() {
        let state = MacSystemControls.readVolume()
        lock.lock()
        snap.hasAudio = state.available
        snap.volumePct = state.percent
        snap.volumeMuted = state.muted
        lock.unlock()
    }

    private func sampleNetwork() {
        var rx: UInt64 = 0
        var tx: UInt64 = 0
        var vpnFound = false
        var vpnIface = ""
        var netUp = false

        var ifap: UnsafeMutablePointer<ifaddrs>?
        if getifaddrs(&ifap) == 0, let first = ifap {
            defer { freeifaddrs(first) }
            var ptr: UnsafeMutablePointer<ifaddrs>? = first
            while let cur = ptr {
                let addr = cur.pointee
                let name = String(cString: addr.ifa_name)
                let flags = Int32(addr.ifa_flags)
                let isUp = (flags & IFF_UP) != 0 && (flags & IFF_RUNNING) != 0
                let isLoopback = (flags & IFF_LOOPBACK) != 0

                if isUp && !isLoopback, let sa = addr.ifa_addr {
                    let family = sa.pointee.sa_family
                    if family == UInt8(AF_LINK), let data = addr.ifa_data {
                        let ifd = data.assumingMemoryBound(to: if_data.self).pointee
                        if name.hasPrefix("en") {
                            rx &+= UInt64(ifd.ifi_ibytes)
                            tx &+= UInt64(ifd.ifi_obytes)
                            if ifd.ifi_ibytes > 0 || ifd.ifi_obytes > 0 {
                                netUp = true
                            }
                        }
                    } else if family == UInt8(AF_INET) {
                        if name.hasPrefix("utun") || name.hasPrefix("ppp") || name.hasPrefix("ipsec") {
                            vpnFound = true
                            vpnIface = name
                        } else if name.hasPrefix("en") {
                            netUp = true
                        }
                    }
                }
                ptr = addr.ifa_next
            }
        }

        let now = Date()
        var downBps: Double = 0
        var upBps: Double = 0
        if let prevT = prevNetTime {
            let dt = now.timeIntervalSince(prevT)
            if dt > 0.2 && rx >= prevRxBytes && tx >= prevTxBytes {
                downBps = Double(rx - prevRxBytes) / dt
                upBps = Double(tx - prevTxBytes) / dt
            }
        }
        prevRxBytes = rx
        prevTxBytes = tx
        prevNetTime = now

        let wifiIface = CWWiFiClient.shared().interface()
        let wifiOn = (wifiIface?.powerOn() ?? false) && ((wifiIface?.transmitRate() ?? 0) > 0)

        lock.lock()
        snap.netDownBps = downBps
        snap.netUpBps = upBps
        snap.vpnUp = vpnFound
        snap.vpnName = vpnIface
        if !vpnFound { snap.vpnCountry = "" }
        snap.netConnected = netUp
        snap.netIsWifi = wifiOn
        lock.unlock()
    }

    private func samplePeripherals() {
        var found: [PeripheralBattery] = []
        var seen = Set<String>()

        let matching = IOServiceMatching("AppleDeviceManagementHIDEventService")
        var iter: io_iterator_t = 0
        if IOServiceGetMatchingServices(0, matching, &iter) == KERN_SUCCESS {
            defer { IOObjectRelease(iter) }
            while case let svc = IOIteratorNext(iter), svc != 0 {
                defer { IOObjectRelease(svc) }
                var propsRef: Unmanaged<CFMutableDictionary>?
                guard IORegistryEntryCreateCFProperties(svc, &propsRef, kCFAllocatorDefault, 0) == KERN_SUCCESS,
                      let dict = propsRef?.takeRetainedValue() as? [String: Any] else { continue }
                guard let pct = dict["BatteryPercent"] as? Int, pct >= 0, pct <= 100 else { continue }
                let product = (dict["Product"] as? String ?? "Bluetooth Device").trimmingCharacters(in: .whitespacesAndNewlines)
                let serial = dict["SerialNumber"] as? String ?? product
                if !seen.insert(serial).inserted { continue }

                let low = product.lowercased()
                let kind: String
                if low.contains("mouse") || low.contains("мыш") { kind = "Mouse" }
                else if low.contains("keyboard") || low.contains("клавиатур") { kind = "Keyboard" }
                else if low.contains("trackpad") { kind = "Other" }
                else if low.contains("airpods") || low.contains("headset") || low.contains("beats") { kind = "Headset" }
                else { kind = "Other" }

                var d = PeripheralBattery()
                d.key = serial
                d.name = product
                d.kind = kind
                d.via = (dict["Transport"] as? String) ?? "BT"
                d.percent = pct
                d.connected = true
                found.append(d)
            }
        }

        lock.lock()
        snap.devices = found
        lock.unlock()
    }

    private func sampleDiskFreeGb() -> Float {
        if let attrs = try? FileManager.default.attributesOfFileSystem(forPath: "/"),
           let free = attrs[.systemFreeSize] as? NSNumber {
            return Float(free.doubleValue / 1_073_741_824.0)
        }
        return -1
    }

    private func samplePing() {
        let p = Process()
        p.executableURL = URL(fileURLWithPath: "/sbin/ping")
        p.arguments = ["-c", "1", "-W", "1000", "1.1.1.1"]
        let pipe = Pipe()
        p.standardOutput = pipe
        p.standardError = Pipe()
        do {
            try p.run()
            p.waitUntilExit()
            let data = pipe.fileHandleForReading.readDataToEndOfFile()
            if p.terminationStatus == 0, let out = String(data: data, encoding: .utf8),
               let r = out.range(of: "time=") {
                let tail = out[r.upperBound...]
                let num = tail.prefix(while: { $0.isNumber || $0 == "." })
                if let ms = Double(num) {
                    lock.lock()
                    snap.pingMs = Int(round(ms))
                    lock.unlock()
                    return
                }
            }
        } catch { }
        lock.lock()
        snap.pingMs = -1
        lock.unlock()
    }

    private func updateVpnCountryIfNeeded() {
        let up = snap.vpnUp
        if !up {
            lastVpnUp = false
            return
        }
        if lastVpnUp && !snap.vpnCountry.isEmpty { return }
        if geoBusy { return }
        lastVpnUp = true
        geoBusy = true

        DispatchQueue.global(qos: .utility).async { [weak self] in
            defer { self?.geoBusy = false }
            guard let url = URL(string: "https://ifconfig.co/country-iso") else { return }
            var req = URLRequest(url: url, timeoutInterval: 2.5)
            req.setValue("PiggyBar/1.1", forHTTPHeaderField: "User-Agent")
            let sem = DispatchSemaphore(value: 0)
            var code = ""
            URLSession.shared.dataTask(with: req) { data, _, _ in
                if let d = data, let raw = String(data: d, encoding: .utf8)?.trimmingCharacters(in: .whitespacesAndNewlines),
                   raw.count == 2 {
                    code = raw.uppercased()
                }
                sem.signal()
            }.resume()
            _ = sem.wait(timeout: .now() + 3.0)
            if !code.isEmpty, let self = self {
                self.lock.lock()
                if self.snap.vpnUp { self.snap.vpnCountry = code }
                self.lock.unlock()
            }
        }
    }

    static func formatSpeed(_ bps: Double) -> String {
        if bps < 1024 { return "0K" }
        let kb = bps / 1024.0
        if kb < 1000 { return String(format: "%.0fK", kb) }
        let mb = kb / 1024.0
        if mb < 10 { return String(format: "%.1fM", mb) }
        return String(format: "%.0fM", mb)
    }
}
