import AppKit
import Foundation

struct MacReleaseInfo {
    let tagName: String
    let version: String
    let title: String
    let htmlUrl: String
    let notes: String
    let isNewer: Bool
}

final class MacUpdateChecker {
    static let currentVersion = "1.2.0"
    static let latestApiUrl = "https://api.github.com/repos/artemka121212/PiggyBar/releases/latest"
    static let releasesPageUrl = "https://github.com/artemka121212/PiggyBar/releases"
    private static let allowedRepoPrefix = "https://github.com/artemka121212/PiggyBar/"

    private var busy = false

    static func normalizeVersion(_ raw: String) -> String {
        var s = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        if s.lowercased().hasPrefix("v") { s = String(s.dropFirst()) }
        if let dash = s.firstIndex(of: "-") { s = String(s[..<dash]) }
        return s.trimmingCharacters(in: .whitespacesAndNewlines)
    }

    static func isVersionNewer(_ latest: String, than current: String) -> Bool {
        let lp = normalizeVersion(latest).split(separator: ".").compactMap { Int($0) }
        let cp = normalizeVersion(current).split(separator: ".").compactMap { Int($0) }
        guard lp.count >= 2, cp.count >= 2 else { return false }
        let count = max(lp.count, cp.count)
        for i in 0..<count {
            let a = i < lp.count ? lp[i] : 0
            let b = i < cp.count ? cp[i] : 0
            if a != b { return a > b }
        }
        return false
    }

    func checkIfDue(settings: AppSettings) {
        guard settings.autoCheckUpdates else { return }
        let now = Date().timeIntervalSince1970
        if settings.lastUpdateCheckUtc > 0 && (now - settings.lastUpdateCheckUtc) < 86400.0 {
            return
        }
        check(settings: settings, manual: false)
    }

    func check(settings: AppSettings, manual: Bool) {
        guard !busy else { return }
        guard let url = URL(string: MacUpdateChecker.latestApiUrl) else { return }
        busy = true

        var req = URLRequest(url: url, timeoutInterval: 6.0)
        req.setValue("PiggyBar/\(MacUpdateChecker.currentVersion)", forHTTPHeaderField: "User-Agent")
        req.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")

        URLSession.shared.dataTask(with: req) { [weak self] data, _, err in
            DispatchQueue.main.async {
                guard let self = self else { return }
                self.busy = false

                guard err == nil, let data = data,
                      let obj = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
                    if manual {
                        self.showInfoAlert(
                            settings: settings,
                            title: settings.language == "ru" ? "Ошибка проверки обновлений" : "Update Check Failed",
                            message: settings.language == "ru"
                                ? "Не удалось связаться с GitHub Releases."
                                : "Could not reach GitHub Releases."
                        )
                    }
                    return
                }

                if (obj["draft"] as? Bool == true) || (obj["prerelease"] as? Bool == true) {
                    if manual { self.showUpToDateAlert(settings: settings) }
                    return
                }

                settings.lastUpdateCheckUtc = Date().timeIntervalSince1970
                settings.save()

                let tag = (obj["tag_name"] as? String) ?? ""
                let ver = MacUpdateChecker.normalizeVersion(tag)
                let title = (obj["name"] as? String) ?? "PiggyBar \(tag)"
                let rawHtml = (obj["html_url"] as? String) ?? ""
                let htmlUrl = rawHtml.hasPrefix(MacUpdateChecker.allowedRepoPrefix) ? rawHtml : MacUpdateChecker.releasesPageUrl
                let notes = MacUpdateChecker.cleanNotes((obj["body"] as? String) ?? "")
                let newer = MacUpdateChecker.isVersionNewer(ver, than: MacUpdateChecker.currentVersion)

                let info = MacReleaseInfo(tagName: tag, version: ver, title: title, htmlUrl: htmlUrl, notes: notes, isNewer: newer)

                if info.isNewer {
                    if !manual && settings.skippedVersion.lowercased() == info.version.lowercased() {
                        return
                    }
                    self.showUpdatePrompt(settings: settings, info: info)
                } else if manual {
                    self.showUpToDateAlert(settings: settings)
                }
            }
        }.resume()
    }

    private func showUpdatePrompt(settings: AppSettings, info: MacReleaseInfo) {
        let ru = settings.language == "ru"
        let alert = NSAlert()
        alert.alertStyle = .informational
        alert.messageText = ru
            ? "Доступно обновление PiggyBar v\(info.version)!"
            : "PiggyBar v\(info.version) Is Available!"

        let header = ru
            ? "Текущая версия: v\(MacUpdateChecker.currentVersion)  →  Новая: v\(info.version)\n\n"
            : "Current version: v\(MacUpdateChecker.currentVersion)  →  Latest: v\(info.version)\n\n"
        let body = info.notes.isEmpty
            ? (ru ? "Откройте страницу релиза GitHub, чтобы загрузить и установить обновление." : "Open GitHub Releases to download and run ./install_macos.sh.")
            : info.notes
        alert.informativeText = header + body

        alert.addButton(withTitle: ru ? "Скачать релиз" : "Download Release")
        alert.addButton(withTitle: ru ? "Позже" : "Later")
        alert.addButton(withTitle: ru ? "Пропустить v\(info.version)" : "Skip v\(info.version)")

        NSApp.activate(ignoringOtherApps: true)
        let response = alert.runModal()
        if response == .alertFirstButtonReturn {
            if let url = URL(string: info.htmlUrl) {
                NSWorkspace.shared.open(url)
            }
        } else if response == .alertThirdButtonReturn {
            settings.skippedVersion = info.version
            settings.save()
        }
    }

    private func showUpToDateAlert(settings: AppSettings) {
        let ru = settings.language == "ru"
        showInfoAlert(
            settings: settings,
            title: ru ? "Обновлений нет" : "PiggyBar Is Up to Date",
            message: ru
                ? "У вас установлена последняя версия PiggyBar v\(MacUpdateChecker.currentVersion)."
                : "You are already running the latest version (v\(MacUpdateChecker.currentVersion))."
        )
    }

    private func showInfoAlert(settings: AppSettings, title: String, message: String) {
        let alert = NSAlert()
        alert.alertStyle = .informational
        alert.messageText = title
        alert.informativeText = message
        alert.addButton(withTitle: "OK")
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
    }

    private static func cleanNotes(_ raw: String) -> String {
        let lines = raw.replacingOccurrences(of: "\r\n", with: "\n").split(separator: "\n", omittingEmptySubsequences: true)
        var kept: [String] = []
        for rawLine in lines {
            var line = rawLine.trimmingCharacters(in: .whitespaces)
            if line.isEmpty { continue }
            if line.lowercased().hasPrefix("### downloads") { break }
            if line.hasPrefix("## ") { continue }
            if line.hasPrefix("### ") {
                line = String(line.dropFirst(4)).trimmingCharacters(in: .whitespaces) + ":"
            } else if line.hasPrefix("- ") || line.hasPrefix("* ") {
                line = "• " + String(line.dropFirst(2)).trimmingCharacters(in: .whitespaces)
            }
            line = line.replacingOccurrences(of: "**", with: "").replacingOccurrences(of: "`", with: "")
            if line.count > 92 { line = String(line.prefix(89)) + "..." }
            kept.append(line)
            if kept.count >= 6 { break }
        }
        return kept.joined(separator: "\n")
    }
}
