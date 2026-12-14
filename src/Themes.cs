using System;
using System.Drawing;

namespace PiggyBar
{
    public enum ColorTheme
    {
        Classic = 0,
        Cyber = 1,
        Matrix = 2,
        Nord = 3,
        Sunset = 4,
        Sakura = 5,
        Winter = 6,
        Mono = 7
    }

    public sealed class ThemePalette
    {
        public ColorTheme Id;
        public Color Cpu;
        public Color Ram;
        public Color Gpu;
        public Color Net;
        public Color Warn;
        public Color Hot;
        public Color Vpn;
        public Color Lang;
        public Color Vol;
        public Color TopBorder;
        public Color StudioBgTop;
        public Color StudioBgBot;
        public Color StudioCardBg;
        public Color StudioAccent;
    }

    public static class Themes
    {
        public const int ThemeCount = 8;

        private static readonly ThemePalette[] Palettes = new ThemePalette[]
        {
            // 0. Classic (Signature warm amber / mint / pink / sky)
            new ThemePalette
            {
                Id = ColorTheme.Classic,
                Cpu = Color.FromArgb(255, 174, 66),
                Ram = Color.FromArgb(62, 218, 138),
                Gpu = Color.FromArgb(255, 118, 168),
                Net = Color.FromArgb(92, 214, 255),
                Warn = Color.FromArgb(255, 186, 68),
                Hot = Color.FromArgb(255, 96, 104),
                Vpn = Color.FromArgb(92, 242, 162),
                Lang = Color.FromArgb(86, 210, 255),
                Vol = Color.FromArgb(72, 202, 255),
                TopBorder = Color.FromArgb(72, 175, 228, 255),
                StudioBgTop = Color.FromArgb(22, 24, 34),
                StudioBgBot = Color.FromArgb(14, 16, 23),
                StudioCardBg = Color.FromArgb(28, 32, 45),
                StudioAccent = Color.FromArgb(98, 178, 255)
            },
            // 1. Cyber (Electric cyan / hot magenta / neon violet)
            new ThemePalette
            {
                Id = ColorTheme.Cyber,
                Cpu = Color.FromArgb(0, 240, 255),
                Ram = Color.FromArgb(255, 62, 168),
                Gpu = Color.FromArgb(186, 110, 255),
                Net = Color.FromArgb(255, 224, 72),
                Warn = Color.FromArgb(255, 184, 56),
                Hot = Color.FromArgb(255, 58, 112),
                Vpn = Color.FromArgb(0, 246, 204),
                Lang = Color.FromArgb(0, 232, 255),
                Vol = Color.FromArgb(186, 110, 255),
                TopBorder = Color.FromArgb(95, 0, 240, 255),
                StudioBgTop = Color.FromArgb(24, 16, 44),
                StudioBgBot = Color.FromArgb(12, 10, 24),
                StudioCardBg = Color.FromArgb(32, 22, 56),
                StudioAccent = Color.FromArgb(0, 236, 255)
            },
            // 2. Matrix (Phosphor emerald / lime / CRT teal)
            new ThemePalette
            {
                Id = ColorTheme.Matrix,
                Cpu = Color.FromArgb(56, 255, 128),
                Ram = Color.FromArgb(148, 255, 84),
                Gpu = Color.FromArgb(0, 232, 186),
                Net = Color.FromArgb(96, 255, 208),
                Warn = Color.FromArgb(212, 255, 72),
                Hot = Color.FromArgb(255, 102, 92),
                Vpn = Color.FromArgb(56, 255, 128),
                Lang = Color.FromArgb(72, 242, 176),
                Vol = Color.FromArgb(56, 255, 128),
                TopBorder = Color.FromArgb(88, 56, 255, 128),
                StudioBgTop = Color.FromArgb(12, 26, 20),
                StudioBgBot = Color.FromArgb(8, 16, 13),
                StudioCardBg = Color.FromArgb(18, 36, 27),
                StudioAccent = Color.FromArgb(56, 242, 132)
            },
            // 3. Nord (Arctic frost blue / aurora mint / glacier violet)
            new ThemePalette
            {
                Id = ColorTheme.Nord,
                Cpu = Color.FromArgb(136, 192, 208),
                Ram = Color.FromArgb(163, 190, 140),
                Gpu = Color.FromArgb(180, 142, 173),
                Net = Color.FromArgb(129, 161, 193),
                Warn = Color.FromArgb(235, 203, 139),
                Hot = Color.FromArgb(191, 97, 106),
                Vpn = Color.FromArgb(143, 188, 187),
                Lang = Color.FromArgb(136, 192, 208),
                Vol = Color.FromArgb(129, 161, 193),
                TopBorder = Color.FromArgb(85, 136, 192, 208),
                StudioBgTop = Color.FromArgb(36, 42, 56),
                StudioBgBot = Color.FromArgb(26, 30, 40),
                StudioCardBg = Color.FromArgb(46, 52, 68),
                StudioAccent = Color.FromArgb(136, 192, 208)
            },
            // 4. Sunset (Coral orange / warm gold / crimson rose)
            new ThemePalette
            {
                Id = ColorTheme.Sunset,
                Cpu = Color.FromArgb(255, 132, 82),
                Ram = Color.FromArgb(255, 210, 96),
                Gpu = Color.FromArgb(255, 92, 148),
                Net = Color.FromArgb(255, 168, 108),
                Warn = Color.FromArgb(255, 176, 68),
                Hot = Color.FromArgb(255, 76, 98),
                Vpn = Color.FromArgb(255, 196, 92),
                Lang = Color.FromArgb(255, 148, 98),
                Vol = Color.FromArgb(255, 164, 92),
                TopBorder = Color.FromArgb(88, 255, 148, 96),
                StudioBgTop = Color.FromArgb(34, 20, 32),
                StudioBgBot = Color.FromArgb(20, 13, 22),
                StudioCardBg = Color.FromArgb(46, 28, 42),
                StudioAccent = Color.FromArgb(255, 142, 92)
            },
            // 5. Sakura (Cherry blossom pink / soft lavender / pastel mint)
            new ThemePalette
            {
                Id = ColorTheme.Sakura,
                Cpu = Color.FromArgb(255, 146, 184),
                Ram = Color.FromArgb(196, 156, 255),
                Gpu = Color.FromArgb(126, 232, 196),
                Net = Color.FromArgb(148, 214, 255),
                Warn = Color.FromArgb(255, 206, 118),
                Hot = Color.FromArgb(255, 104, 134),
                Vpn = Color.FromArgb(138, 238, 202),
                Lang = Color.FromArgb(164, 214, 255),
                Vol = Color.FromArgb(255, 156, 194),
                TopBorder = Color.FromArgb(88, 255, 168, 204),
                StudioBgTop = Color.FromArgb(34, 22, 38),
                StudioBgBot = Color.FromArgb(20, 15, 26),
                StudioCardBg = Color.FromArgb(44, 30, 50),
                StudioAccent = Color.FromArgb(255, 148, 188)
            },
            // 6. Winter (Festive frost cyan / pine green / starlight gold)
            new ThemePalette
            {
                Id = ColorTheme.Winter,
                Cpu = Color.FromArgb(118, 226, 255),
                Ram = Color.FromArgb(72, 226, 146),
                Gpu = Color.FromArgb(255, 212, 82),
                Net = Color.FromArgb(166, 224, 255),
                Warn = Color.FromArgb(255, 196, 76),
                Hot = Color.FromArgb(255, 92, 108),
                Vpn = Color.FromArgb(84, 238, 164),
                Lang = Color.FromArgb(124, 224, 255),
                Vol = Color.FromArgb(124, 224, 255),
                TopBorder = Color.FromArgb(95, 168, 232, 255),
                StudioBgTop = Color.FromArgb(16, 26, 46),
                StudioBgBot = Color.FromArgb(10, 16, 30),
                StudioCardBg = Color.FromArgb(24, 38, 62),
                StudioAccent = Color.FromArgb(118, 226, 255)
            },
            // 7. Mono (Minimalist stealth silver / cool graphite / pearl)
            new ThemePalette
            {
                Id = ColorTheme.Mono,
                Cpu = Color.FromArgb(238, 244, 252),
                Ram = Color.FromArgb(188, 198, 216),
                Gpu = Color.FromArgb(214, 224, 240),
                Net = Color.FromArgb(164, 176, 196),
                Warn = Color.FromArgb(255, 200, 96),
                Hot = Color.FromArgb(255, 108, 114),
                Vpn = Color.FromArgb(228, 236, 248),
                Lang = Color.FromArgb(204, 214, 232),
                Vol = Color.FromArgb(216, 224, 238),
                TopBorder = Color.FromArgb(56, 255, 255, 255),
                StudioBgTop = Color.FromArgb(24, 25, 29),
                StudioBgBot = Color.FromArgb(14, 15, 18),
                StudioCardBg = Color.FromArgb(34, 36, 42),
                StudioAccent = Color.FromArgb(216, 224, 238)
            }
        };

        public static ThemePalette Get(ColorTheme theme)
        {
            int idx = (int)theme;
            if (idx < 0 || idx >= Palettes.Length) idx = 0;
            return Palettes[idx];
        }
    }
}
