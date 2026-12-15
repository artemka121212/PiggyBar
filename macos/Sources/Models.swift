import AppKit
import Foundation

enum BarStyle: Int, CaseIterable {
    case wave = 0
    case led = 1
    case bars = 2
    case digits = 3
    case pixel = 4
    case gauge = 5
    case matrix = 6
    case rings = 7
    case dual = 8
    case pulse = 9
    case speedo = 10
}

enum ColorTheme: Int, CaseIterable {
    case classic = 0
    case cyber = 1
    case matrix = 2
    case nord = 3
    case sunset = 4
    case sakura = 5
    case winter = 6
    case mono = 7
}

enum PigCharacter: Int, CaseIterable {
    case pinky = 0
    case boar = 1
    case cyber = 2
    case goldie = 3
    case family = 4
    case ginger = 5
    case tuxedo = 6
    case corgi = 7
    case husky = 8
    case fox = 9
    case bunny = 10
    case duck = 11
}

enum PigMood {
    case chill
    case trot
    case sprint
    case turbo
    case happy
}

struct ThemePalette {
    let id: ColorTheme
    let cpu: NSColor
    let ram: NSColor
    let gpu: NSColor
    let net: NSColor
    let warn: NSColor
    let hot: NSColor
    let vpn: NSColor
    let vol: NSColor
    let studioBgTop: NSColor
    let studioBgBot: NSColor
    let studioCardBg: NSColor
    let studioAccent: NSColor
}

struct Themes {
    static let all: [ThemePalette] = [
        ThemePalette(
            id: .classic,
            cpu: NSColor(srgbRed: 1.0, green: 0.68, blue: 0.26, alpha: 1),
            ram: NSColor(srgbRed: 0.24, green: 0.85, blue: 0.54, alpha: 1),
            gpu: NSColor(srgbRed: 1.0, green: 0.46, blue: 0.66, alpha: 1),
            net: NSColor(srgbRed: 0.36, green: 0.84, blue: 1.0, alpha: 1),
            warn: NSColor(srgbRed: 1.0, green: 0.76, blue: 0.26, alpha: 1),
            hot: NSColor(srgbRed: 1.0, green: 0.34, blue: 0.38, alpha: 1),
            vpn: NSColor(srgbRed: 0.26, green: 0.87, blue: 0.54, alpha: 1),
            vol: NSColor(srgbRed: 0.40, green: 0.78, blue: 1.0, alpha: 1),
            studioBgTop: NSColor(srgbRed: 0.08, green: 0.09, blue: 0.13, alpha: 1),
            studioBgBot: NSColor(srgbRed: 0.05, green: 0.06, blue: 0.09, alpha: 1),
            studioCardBg: NSColor(srgbRed: 0.11, green: 0.13, blue: 0.18, alpha: 1),
            studioAccent: NSColor(srgbRed: 0.40, green: 0.77, blue: 1.0, alpha: 1)
        ),
        ThemePalette(
            id: .cyber,
            cpu: NSColor(srgbRed: 0.0, green: 0.91, blue: 1.0, alpha: 1),
            ram: NSColor(srgbRed: 0.72, green: 0.43, blue: 1.0, alpha: 1),
            gpu: NSColor(srgbRed: 1.0, green: 0.24, blue: 0.73, alpha: 1),
            net: NSColor(srgbRed: 0.28, green: 0.96, blue: 0.75, alpha: 1),
            warn: NSColor(srgbRed: 1.0, green: 0.78, blue: 0.22, alpha: 1),
            hot: NSColor(srgbRed: 1.0, green: 0.24, blue: 0.44, alpha: 1),
            vpn: NSColor(srgbRed: 0.20, green: 0.95, blue: 0.78, alpha: 1),
            vol: NSColor(srgbRed: 0.0, green: 0.91, blue: 1.0, alpha: 1),
            studioBgTop: NSColor(srgbRed: 0.09, green: 0.07, blue: 0.17, alpha: 1),
            studioBgBot: NSColor(srgbRed: 0.05, green: 0.04, blue: 0.11, alpha: 1),
            studioCardBg: NSColor(srgbRed: 0.13, green: 0.10, blue: 0.22, alpha: 1),
            studioAccent: NSColor(srgbRed: 0.0, green: 0.91, blue: 1.0, alpha: 1)
        ),
        ThemePalette(
            id: .matrix,
            cpu: NSColor(srgbRed: 0.24, green: 0.95, blue: 0.46, alpha: 1),
            ram: NSColor(srgbRed: 0.48, green: 0.98, blue: 0.62, alpha: 1),
            gpu: NSColor(srgbRed: 0.16, green: 0.85, blue: 0.68, alpha: 1),
            net: NSColor(srgbRed: 0.40, green: 0.92, blue: 0.55, alpha: 1),
            warn: NSColor(srgbRed: 0.78, green: 0.95, blue: 0.28, alpha: 1),
            hot: NSColor(srgbRed: 1.0, green: 0.36, blue: 0.36, alpha: 1),
            vpn: NSColor(srgbRed: 0.24, green: 0.95, blue: 0.46, alpha: 1),
            vol: NSColor(srgbRed: 0.34, green: 0.92, blue: 0.58, alpha: 1),
            studioBgTop: NSColor(srgbRed: 0.04, green: 0.10, blue: 0.06, alpha: 1),
            studioBgBot: NSColor(srgbRed: 0.02, green: 0.06, blue: 0.04, alpha: 1),
            studioCardBg: NSColor(srgbRed: 0.07, green: 0.14, blue: 0.09, alpha: 1),
            studioAccent: NSColor(srgbRed: 0.26, green: 0.94, blue: 0.48, alpha: 1)
        ),
        ThemePalette(
            id: .nord,
            cpu: NSColor(srgbRed: 0.53, green: 0.75, blue: 0.82, alpha: 1),
            ram: NSColor(srgbRed: 0.64, green: 0.75, blue: 0.55, alpha: 1),
            gpu: NSColor(srgbRed: 0.71, green: 0.56, blue: 0.68, alpha: 1),
            net: NSColor(srgbRed: 0.51, green: 0.63, blue: 0.76, alpha: 1),
            warn: NSColor(srgbRed: 0.92, green: 0.80, blue: 0.55, alpha: 1),
            hot: NSColor(srgbRed: 0.75, green: 0.38, blue: 0.42, alpha: 1),
            vpn: NSColor(srgbRed: 0.64, green: 0.75, blue: 0.55, alpha: 1),
            vol: NSColor(srgbRed: 0.53, green: 0.75, blue: 0.82, alpha: 1),
            studioBgTop: NSColor(srgbRed: 0.14, green: 0.16, blue: 0.21, alpha: 1),
            studioBgBot: NSColor(srgbRed: 0.10, green: 0.12, blue: 0.16, alpha: 1),
            studioCardBg: NSColor(srgbRed: 0.18, green: 0.21, blue: 0.27, alpha: 1),
            studioAccent: NSColor(srgbRed: 0.53, green: 0.75, blue: 0.82, alpha: 1)
        ),
        ThemePalette(
            id: .sunset,
            cpu: NSColor(srgbRed: 1.0, green: 0.56, blue: 0.32, alpha: 1),
            ram: NSColor(srgbRed: 1.0, green: 0.80, blue: 0.34, alpha: 1),
            gpu: NSColor(srgbRed: 0.98, green: 0.35, blue: 0.56, alpha: 1),
            net: NSColor(srgbRed: 0.64, green: 0.66, blue: 1.0, alpha: 1),
            warn: NSColor(srgbRed: 1.0, green: 0.74, blue: 0.26, alpha: 1),
            hot: NSColor(srgbRed: 1.0, green: 0.30, blue: 0.36, alpha: 1),
            vpn: NSColor(srgbRed: 0.32, green: 0.88, blue: 0.64, alpha: 1),
            vol: NSColor(srgbRed: 1.0, green: 0.66, blue: 0.36, alpha: 1),
            studioBgTop: NSColor(srgbRed: 0.15, green: 0.08, blue: 0.12, alpha: 1),
            studioBgBot: NSColor(srgbRed: 0.09, green: 0.05, blue: 0.08, alpha: 1),
            studioCardBg: NSColor(srgbRed: 0.20, green: 0.11, blue: 0.16, alpha: 1),
            studioAccent: NSColor(srgbRed: 1.0, green: 0.55, blue: 0.38, alpha: 1)
        ),
        ThemePalette(
            id: .sakura,
            cpu: NSColor(srgbRed: 1.0, green: 0.55, blue: 0.76, alpha: 1),
            ram: NSColor(srgbRed: 0.48, green: 0.89, blue: 0.76, alpha: 1),
            gpu: NSColor(srgbRed: 0.86, green: 0.62, blue: 1.0, alpha: 1),
            net: NSColor(srgbRed: 0.56, green: 0.84, blue: 1.0, alpha: 1),
            warn: NSColor(srgbRed: 1.0, green: 0.78, blue: 0.42, alpha: 1),
            hot: NSColor(srgbRed: 1.0, green: 0.36, blue: 0.48, alpha: 1),
            vpn: NSColor(srgbRed: 0.44, green: 0.90, blue: 0.68, alpha: 1),
            vol: NSColor(srgbRed: 1.0, green: 0.64, blue: 0.82, alpha: 1),
            studioBgTop: NSColor(srgbRed: 0.14, green: 0.09, blue: 0.15, alpha: 1),
            studioBgBot: NSColor(srgbRed: 0.09, green: 0.06, blue: 0.10, alpha: 1),
            studioCardBg: NSColor(srgbRed: 0.18, green: 0.12, blue: 0.19, alpha: 1),
            studioAccent: NSColor(srgbRed: 1.0, green: 0.58, blue: 0.78, alpha: 1)
        ),
        ThemePalette(
            id: .winter,
            cpu: NSColor(srgbRed: 0.48, green: 0.86, blue: 1.0, alpha: 1),
            ram: NSColor(srgbRed: 0.56, green: 0.94, blue: 0.86, alpha: 1),
            gpu: NSColor(srgbRed: 0.74, green: 0.78, blue: 1.0, alpha: 1),
            net: NSColor(srgbRed: 0.68, green: 0.92, blue: 1.0, alpha: 1),
            warn: NSColor(srgbRed: 1.0, green: 0.82, blue: 0.44, alpha: 1),
            hot: NSColor(srgbRed: 1.0, green: 0.42, blue: 0.48, alpha: 1),
            vpn: NSColor(srgbRed: 0.44, green: 0.90, blue: 0.76, alpha: 1),
            vol: NSColor(srgbRed: 0.58, green: 0.88, blue: 1.0, alpha: 1),
            studioBgTop: NSColor(srgbRed: 0.06, green: 0.11, blue: 0.19, alpha: 1),
            studioBgBot: NSColor(srgbRed: 0.04, green: 0.07, blue: 0.13, alpha: 1),
            studioCardBg: NSColor(srgbRed: 0.09, green: 0.15, blue: 0.25, alpha: 1),
            studioAccent: NSColor(srgbRed: 0.55, green: 0.86, blue: 1.0, alpha: 1)
        ),
        ThemePalette(
            id: .mono,
            cpu: NSColor(srgbRed: 0.90, green: 0.93, blue: 0.97, alpha: 1),
            ram: NSColor(srgbRed: 0.74, green: 0.79, blue: 0.86, alpha: 1),
            gpu: NSColor(srgbRed: 0.58, green: 0.65, blue: 0.74, alpha: 1),
            net: NSColor(srgbRed: 0.82, green: 0.86, blue: 0.92, alpha: 1),
            warn: NSColor(srgbRed: 0.96, green: 0.82, blue: 0.42, alpha: 1),
            hot: NSColor(srgbRed: 1.0, green: 0.38, blue: 0.42, alpha: 1),
            vpn: NSColor(srgbRed: 0.46, green: 0.88, blue: 0.64, alpha: 1),
            vol: NSColor(srgbRed: 0.88, green: 0.91, blue: 0.96, alpha: 1),
            studioBgTop: NSColor(srgbRed: 0.10, green: 0.11, blue: 0.13, alpha: 1),
            studioBgBot: NSColor(srgbRed: 0.06, green: 0.07, blue: 0.09, alpha: 1),
            studioCardBg: NSColor(srgbRed: 0.14, green: 0.15, blue: 0.18, alpha: 1),
            studioAccent: NSColor(srgbRed: 0.86, green: 0.89, blue: 0.95, alpha: 1)
        )
    ]

    static func get(_ theme: ColorTheme) -> ThemePalette {
        return all[max(0, min(all.count - 1, theme.rawValue))]
    }
}

struct PeripheralBattery {
    var key: String = ""
    var name: String = ""
    var kind: String = "Other" // Mouse, Keyboard, Headset, Gamepad, Other
    var via: String = "BT"
    var percent: Int = -1
    var charging: Bool = false
    var asleep: Bool = false
    var connected: Bool = true
}

struct TelemetrySnapshot {
    var cpuPct: Float = 0
    var ramPct: Float = 0
    var ramUsedGb: Float = 0
    var ramTotalGb: Float = 0
    var gpuPct: Float = 0
    var netDownBps: Double = 0
    var netUpBps: Double = 0
    var pingMs: Int = -1
    var vpnUp: Bool = false
    var vpnName: String = ""
    var vpnCountry: String = ""
    var cpuModel: String = "Apple Silicon"
    var gpuModel: String = "Apple GPU"
    var hasBattery: Bool = false
    var batteryPct: Int = -1
    var batteryCharging: Bool = false
    var batteryMinutesLeft: Int = -1
    var hasAudio: Bool = false
    var volumePct: Int = -1
    var volumeMuted: Bool = false
    var netConnected: Bool = false
    var netIsWifi: Bool = false
    var cpuTempC: Float = -1
    var gpuTempC: Float = -1
    var diskFreeGb: Float = -1
    var cpuHistory: [Float] = Array(repeating: 0, count: 24)
    var ramHistory: [Float] = Array(repeating: 0, count: 24)
    var gpuHistory: [Float] = Array(repeating: 0, count: 24)
    var netHistory: [Float] = Array(repeating: 0, count: 24)
    var devices: [PeripheralBattery] = []
}

struct LangPack {
    let code: String
    let shortBadge: String
    let nativeName: String
    let moodChill: String
    let moodTrot: String
    let moodSprint: String
    let moodTurbo: String
    let moodHappy: String
    let btnXmas: String
    let btnPetFmt: String
    let secStyle: String
    let secTheme: String
    let secPets: String
    let secLang: String
    let btnQuit: String
    let styleShort: [String]
    let themeNames: [String]
    let petShort: [String]
    let petQuips: [String]
    let quipHappyPig: String
    let quipHappyCat: String
    let quipHappyDog: String
    let quipHappyFriend: String
    let quipTurboFmt: String
    let quipRamFmt: String
    let quipSprint: String
    let quipNewYear: String
    let quipVpnFmt: String
    let quipTrot: String
    let quipChill: String
}

struct Localization {
    static let all: [LangPack] = [
        LangPack(
            code: "en", shortBadge: "EN", nativeName: "English",
            moodChill: "CHILLING", moodTrot: "TROTTING", moodSprint: "SPRINT", moodTurbo: "TURBO!", moodHappy: "HAPPY!",
            btnXmas: "Xmas", btnPetFmt: "Pet (%d)",
            secStyle: "CHART STYLE", secTheme: "COLOR SCHEME", secPets: "PET CREW", secLang: "LANGUAGE",
            btnQuit: "Quit",
            styleShort: ["Wave", "LED", "Bars", "Digits", "Pixel", "Gauge", "Matrix", "Rings", "Dual", "Pulse", "Speedo"],
            themeNames: ["Classic", "Cyber", "Matrix", "Nord", "Sunset", "Sakura", "Winter", "Mono"],
            petShort: ["Pinky", "Boar", "Cyber", "Goldie", "Family", "Ginger", "Tuxedo", "Corgi", "Husky", "Fox", "Bunny", "Duck"],
            petQuips: [
                "Oink-tastic! Best ear scratches on this Mac!",
                "Zero lag, pure vibes! Pet me one more time!",
                "Running smoothly at peak coziness!",
                "A happy companion boosts FPS by 12%!"
            ],
            quipHappyPig: "Oink-oink! Thanks for the pets!",
            quipHappyCat: "Purrr... *making biscuits on menu bar*",
            quipHappyDog: "Woof! *happy tail wagging*",
            quipHappyFriend: "Yay! So cozy, pet me again!",
            quipTurboFmt: "TURBO! CPU %.0f%% / GPU %.0f%%!",
            quipRamFmt: "RAM getting cozy (%.1f GB)!",
            quipSprint: "Working hard, little paws flying!",
            quipNewYear: "Happy New Year! Cozy snow & tree!",
            quipVpnFmt: "VPN shield up (%@) — encrypted!",
            quipTrot: "Trotting nicely along the menu bar!",
            quipChill: "All chill and cozy... zZ"
        ),
        LangPack(
            code: "ru", shortBadge: "RU", nativeName: "Русский",
            moodChill: "ОТДЫХАЕТ", moodTrot: "БЕЖИТ", moodSprint: "СПРИНТ", moodTurbo: "ТУРБО!", moodHappy: "СЧАСТЛИВ!",
            btnXmas: "Ёлка", btnPetFmt: "Гладить (%d)",
            secStyle: "СТИЛЬ ГРАФИКОВ", secTheme: "ЦВЕТОВАЯ ГАММА", secPets: "ПИТОМЦЫ", secLang: "ЯЗЫК",
            btnQuit: "Выход",
            styleShort: ["Волна", "LED", "Полосы", "Цифры", "Пиксель", "Дуга", "Спектр", "Кольцо", "Дуэт", "Пульс", "Спидом."],
            themeNames: ["Классик", "Кибер", "Матрица", "Норд", "Закат", "Сакура", "Зима", "Моно"],
            petShort: ["Пинки", "Кабан", "Кибер", "Голди", "Семья", "Рыжик", "Смоки", "Корги", "Хаски", "Лиса", "Зайка", "Утёнок"],
            petQuips: [
                "Ну ты тигр, ну ты даёшь! Погладь ещё!",
                "Одобряю, по-царски! Плюс сто к карме и FPS!",
                "Чисто на расслабоне, без суеты!",
                "Пять минут — полёт нормальный! Чеши за ушком!"
            ],
            quipHappyPig: "Хрю-хрю! Спасибо за поглаживание!",
            quipHappyCat: "Муррр... *топчет лапками панель*",
            quipHappyDog: "Гав! *радостно виляет хвостом*",
            quipHappyFriend: "Уиии! Как приятно, ещё!",
            quipTurboFmt: "ТУРБО! CPU %.0f%% / GPU %.0f%%!",
            quipRamFmt: "ОЗУ плотненько забита (%.1f ГБ)!",
            quipSprint: "Работаем вовсю, лапки мелькают!",
            quipNewYear: "С Новым годом! Уютный снежок и ёлочка!",
            quipVpnFmt: "VPN активен (%@) — под защитой!",
            quipTrot: "Отлично бежим по строке меню!",
            quipChill: "Всё спокойно и уютно... zZ"
        )
    ]

    static func normalize(_ code: String?) -> String {
        guard let raw = code?.lowercased().trimmingCharacters(in: .whitespacesAndNewlines), !raw.isEmpty else {
            return "en"
        }
        let prefix = String(raw.prefix(2))
        if prefix == "ru" || prefix == "be" || prefix == "uk" { return "ru" }
        return "en"
    }

    static func get(_ code: String?) -> LangPack {
        let norm = normalize(code)
        return all.first(where: { $0.code == norm }) ?? all[0]
    }
}

final class AppSettings {
    static let defaultModuleOrder = "tree,pet,cpu,ram,gpu,temp,net,ping,vpn,devices,battery,volume"
    static let allModuleIds = ["tree", "pet", "cpu", "ram", "gpu", "temp", "net", "ping", "vpn", "devices", "battery", "volume"]

    var style: BarStyle = .speedo
    var theme: ColorTheme = .classic
    var pig: PigCharacter = .pinky
    var showPig: Bool = true
    var showCpu: Bool = true
    var showRam: Bool = true
    var showGpu: Bool = true
    var showTemps: Bool = true
    var showNet: Bool = false
    var showPing: Bool = false
    var showVpn: Bool = true
    var showDevices: Bool = true
    var showBattery: Bool = true
    var showVolume: Bool = true
    var newYearMode: Bool = true
    var language: String = "en"
    var moduleOrder: String = AppSettings.defaultModuleOrder
    var moduleGap: Int = 8
    var oinkCount: Int = 0
    var autoCheckUpdates: Bool = true
    var skippedVersion: String = ""
    var lastUpdateCheckUtc: Double = 0

    private static let d = UserDefaults.standard

    static func load() -> AppSettings {
        let s = AppSettings()
        if d.object(forKey: "PiggyBar_Initialized") == nil {
            s.save()
            return s
        }
        s.style = BarStyle(rawValue: max(0, min(BarStyle.allCases.count - 1, d.integer(forKey: "Style")))) ?? .speedo
        s.theme = ColorTheme(rawValue: max(0, min(ColorTheme.allCases.count - 1, d.integer(forKey: "Theme")))) ?? .classic
        s.pig = PigCharacter(rawValue: max(0, min(PigCharacter.allCases.count - 1, d.integer(forKey: "Pig")))) ?? .pinky
        s.showPig = d.object(forKey: "ShowPig") as? Bool ?? true
        s.showCpu = d.object(forKey: "ShowCpu") as? Bool ?? true
        s.showRam = d.object(forKey: "ShowRam") as? Bool ?? true
        s.showGpu = d.object(forKey: "ShowGpu") as? Bool ?? true
        s.showTemps = d.object(forKey: "ShowTemps") as? Bool ?? true
        s.showNet = d.object(forKey: "ShowNet") as? Bool ?? false
        s.showPing = d.object(forKey: "ShowPing") as? Bool ?? false
        s.showVpn = d.object(forKey: "ShowVpn") as? Bool ?? true
        s.showDevices = d.object(forKey: "ShowDevices") as? Bool ?? true
        s.showBattery = d.object(forKey: "ShowBattery") as? Bool ?? true
        s.showVolume = d.object(forKey: "ShowVolume") as? Bool ?? true
        s.newYearMode = d.object(forKey: "NewYearMode") as? Bool ?? true
        if let lang = d.string(forKey: "Language") {
            s.language = Localization.normalize(lang)
        }
        if let ord = d.string(forKey: "ModuleOrder"), !ord.isEmpty {
            s.moduleOrder = ord
        }
        let gap = d.integer(forKey: "ModuleGap")
        s.moduleGap = gap > 0 ? max(3, min(20, gap)) : 8
        s.oinkCount = d.integer(forKey: "OinkCount")
        s.autoCheckUpdates = d.object(forKey: "AutoCheckUpdates") as? Bool ?? true
        s.skippedVersion = d.string(forKey: "SkippedVersion") ?? ""
        s.lastUpdateCheckUtc = d.double(forKey: "LastUpdateCheckUtc")
        return s
    }

    func save() {
        let d = AppSettings.d
        d.set(true, forKey: "PiggyBar_Initialized")
        d.set(style.rawValue, forKey: "Style")
        d.set(theme.rawValue, forKey: "Theme")
        d.set(pig.rawValue, forKey: "Pig")
        d.set(showPig, forKey: "ShowPig")
        d.set(showCpu, forKey: "ShowCpu")
        d.set(showRam, forKey: "ShowRam")
        d.set(showGpu, forKey: "ShowGpu")
        d.set(showTemps, forKey: "ShowTemps")
        d.set(showNet, forKey: "ShowNet")
        d.set(showPing, forKey: "ShowPing")
        d.set(showVpn, forKey: "ShowVpn")
        d.set(showDevices, forKey: "ShowDevices")
        d.set(showBattery, forKey: "ShowBattery")
        d.set(showVolume, forKey: "ShowVolume")
        d.set(newYearMode, forKey: "NewYearMode")
        d.set(language, forKey: "Language")
        d.set(getOrderedModules().joined(separator: ","), forKey: "ModuleOrder")
        d.set(moduleGap, forKey: "ModuleGap")
        d.set(oinkCount, forKey: "OinkCount")
        d.set(autoCheckUpdates, forKey: "AutoCheckUpdates")
        d.set(skippedVersion, forKey: "SkippedVersion")
        d.set(lastUpdateCheckUtc, forKey: "LastUpdateCheckUtc")
    }

    func getOrderedModules() -> [String] {
        var result: [String] = []
        var seen = Set<String>()
        for raw in moduleOrder.split(separator: ",") {
            let id = raw.trimmingCharacters(in: .whitespaces).lowercased()
            if AppSettings.allModuleIds.contains(id) && !seen.contains(id) {
                seen.insert(id)
                result.append(id)
            }
        }
        for id in AppSettings.allModuleIds where !seen.contains(id) {
            result.append(id)
        }
        return result
    }

    func isModuleEnabled(_ id: String) -> Bool {
        switch id {
        case "tree": return newYearMode
        case "pet": return showPig
        case "cpu": return showCpu
        case "ram": return showRam
        case "gpu": return showGpu
        case "temp": return showTemps
        case "net": return showNet
        case "ping": return showPing
        case "vpn": return showVpn
        case "devices": return showDevices
        case "battery": return showBattery
        case "volume": return showVolume
        default: return false
        }
    }

    func setModuleEnabled(_ id: String, _ enabled: Bool) {
        switch id {
        case "tree": newYearMode = enabled
        case "pet": showPig = enabled
        case "cpu": showCpu = enabled
        case "ram": showRam = enabled
        case "gpu": showGpu = enabled
        case "temp": showTemps = enabled
        case "net": showNet = enabled
        case "ping": showPing = enabled
        case "vpn": showVpn = enabled
        case "devices": showDevices = enabled
        case "battery": showBattery = enabled
        case "volume": showVolume = enabled
        default: break
        }
    }
}
