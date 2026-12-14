using System;
using System.Drawing;

namespace PiggyBar
{
    public enum PigMood
    {
        Chill,
        Trot,
        Sprint,
        Turbo,
        Happy
    }

    public struct RgbColor
    {
        public byte R, G, B;
        public RgbColor(byte r, byte g, byte b) { R = r; G = g; B = b; }
    }

    public static class PixelPigs
    {
        public const int PetCount = 12;

        // 20x14 pixel art templates (facing right)
        // Legend:
        // '.' transparent
        // 'B' body main fur/skin
        // 'L' light highlight / belly / white mask / white paws / chest ruff
        // 'S' body shadow / stripe / back saddle / wing
        // 'O' dark fur accent / ear rim / outline detail
        // 'N' snout / nose / orange duck bill
        // 'D' dark hoof / black nose tip / black socks / webbed feet
        // 'E' eye primary
        // 'W' pure white glint / whiskers / tail tip / tusks
        // 'C' pink cheek blush / happy tongue
        // 'T' tail primary
        // 'A' ear inner pink / special accent
        // 'K' collar / extra accent

        // ==================== PIGS (20x14) ====================
        private static readonly string[] PigFrame0 = new string[]
        {
            "....................",
            "....................",
            "...........AA..AA...",
            "..........ABB..BBA..",
            "..TT....BBBBBBBBBBB.",
            ".T..T..LLLLLLLLLLBB.",
            "..TT..BBBBBBBBBBBBB.",
            "....T.BBBBBBBEWBBNNN",
            ".....BBBBBBBBBBBBNND",
            ".....BBBBBBBCBBBBNNN",
            "......SSBBBBBBBBBB..",
            "......BB.BB..BB.BB..",
            "......DD.DD..DD.DD..",
            "...................."
        };

        private static readonly string[] PigFrame1 = new string[]
        {
            "....................",
            "....................",
            "...........AA..AA...",
            ".TT.......ABB..BBA..",
            "..T.....BBBBBBBBBBB.",
            "..TT...LLLLLLLLLLBB.",
            "....T.BBBBBBBBBBBBB.",
            ".....BBBBBBBBEWBBNNN",
            ".....BBBBBBBBBBBBNND",
            ".....BBBBBBBCBBBBNNN",
            "......SSBBBBBBBBBB..",
            ".....BB...BB...BB...",
            ".....DD...DD...DD...",
            "...................."
        };

        private static readonly string[] PigFrame2 = new string[]
        {
            "....................",
            "...........AA..AA...",
            "..........ABB..BBA..",
            "..TT....BBBBBBBBBBB.",
            "..T....LLLLLLLLLLBB.",
            "...TT.BBBBBBBBBBBBB.",
            ".....BBBBBBBBEWBBNNN",
            ".....BBBBBBBBBBBBNND",
            ".....BBBBBBBCBBBBNNN",
            "......SSBBBBBBBBBB..",
            ".......BB.BB..BB....",
            ".......DD.DD..DD....",
            "....................",
            "...................."
        };

        private static readonly string[] PigFrame3 = new string[]
        {
            "....................",
            "....................",
            "...........AA..AA...",
            "..........ABB..BBA..",
            "..T.....BBBBBBBBBBB.",
            ".T..T..LLLLLLLLLLBB.",
            "..TT..BBBBBBBBBBBBB.",
            "....T.BBBBBBBEWBBNNN",
            ".....BBBBBBBBBBBBNND",
            ".....BBBBBBBCBBBBNNN",
            "......SSBBBBBBBBBB..",
            "......BB..BB....BB..",
            "......DD..DD....DD..",
            "...................."
        };

        // Mini piglet (9x8) for Family mode
        private static readonly string[] MiniPig0 = new string[]
        {
            "....A.A..",
            ".T.BBBB..",
            "..BBBBBN.",
            "..BBBBEND",
            "..BBBCNNN",
            "...SBBBB.",
            "...B..B..",
            "...D..D.."
        };

        private static readonly string[] MiniPig1 = new string[]
        {
            "....A.A..",
            "..TBBBB..",
            "..BBBBBN.",
            "..BBBBEND",
            "..BBBCNNN",
            "...SBBBB.",
            "..B....B.",
            "..D....D."
        };

        // ==================== CATS: GINGER & TUXEDO (20x14) ====================
        // Distinct elevated round cat head, tall pointed triangular ears, whiskers, slim back, high S-tail, long legs!
        private static readonly string[] CatFrame0 = new string[]
        {
            "....................",
            "..TT.......B....B...",
            ".T..T.....BAB..BAB..",
            ".T........BBBBBBBB..",
            "..T.......BSBBBBSB..",
            "..T.......BBEWBBBW..",
            "...T..SSBBBBBBBNWW..",
            "....TBBBSBBBBBLLWW..",
            "....BBBBBBBBBBLL....",
            ".....BBLLLLBBBLL....",
            ".....BB..BB..BB.....",
            ".....BB..BB..BB.....",
            ".....LL..LL..LL.....",
            "...................."
        };

        private static readonly string[] CatFrame1 = new string[]
        {
            "....................",
            "...TT......B....B...",
            "..T..T....BAB..BAB..",
            "..T.......BBBBBBBB..",
            "..T.......BSBBBBSB..",
            "...T......BBEWBBBW..",
            "...T..SSBBBBBBBNWW..",
            "....TBBBSBBBBBLLWW..",
            "....BBBBBBBBBBLL....",
            ".....BBLLLLBBBLL....",
            "....BB....BB...BB...",
            "....BB....BB...BB...",
            "....LL....LL...LL...",
            "...................."
        };

        private static readonly string[] CatFrame2 = new string[]
        {
            "..TT.......B....B...",
            ".T..T.....BAB..BAB..",
            "..T.......BBBBBBBB..",
            "..T.......BSBBBBSB..",
            "...T......BBEWBBBW..",
            "....T.SSBBBBBBBNWW..",
            "....TBBBSBBBBBLLWW..",
            "....BBBBBBBBBBLL....",
            ".....BBLLLLBBBLL....",
            "......BB..BB..BB....",
            "......BB..BB..BB....",
            "......LL..LL..LL....",
            "....................",
            "...................."
        };

        private static readonly string[] CatFrame3 = new string[]
        {
            "....................",
            ".TT........B....B...",
            "T..T......BAB..BAB..",
            ".T........BBBBBBBB..",
            "..T.......BSBBBBSB..",
            "..T.......BBEWBBBW..",
            "...T..SSBBBBBBBNWW..",
            "....TBBBSBBBBBLLWW..",
            "....BBBBBBBBBBLL....",
            ".....BBLLLLBBBLL....",
            ".....BB...BB...BB...",
            ".....BB...BB...BB...",
            ".....LL...LL...LL...",
            "...................."
        };

        // ==================== HUSKY (20x14 — OWN WOLF/HUSKY SILHOUETTE!) ====================
        // Pointed wolf ears, dark charcoal mask & saddle, bright white cheek/snout/chest ruff, ice-blue eye, curled plume tail!
        private static readonly string[] HuskyFrame0 = new string[]
        {
            "....................",
            "..........O...O.....",
            "..OO.....OBL.OBL....",
            ".OLLT....OOOOOOO....",
            ".O..T....OOBOOOB....",
            "..T..OOOOOBLEWBLL...",
            "...TOOOOOOBLLLLLD...",
            "....OBBBBBBLLKKC....",
            "....BBBBLLLLLL......",
            ".....BBLLLLLLL......",
            ".....BB.B..BB.B.....",
            ".....LL.L..LL.L.....",
            ".....LL.L..LL.L.....",
            "...................."
        };

        private static readonly string[] HuskyFrame1 = new string[]
        {
            "....................",
            "..........O...O.....",
            "...OO....OBL.OBL....",
            "..OLLT...OOOOOOO....",
            "..O.T....OOBOOOB....",
            "...T.OOOOOBLEWBLL...",
            "...TOOOOOOBLLLLLD...",
            "....OBBBBBBLLKKC....",
            "....BBBBLLLLLL......",
            ".....BBLLLLLLL......",
            "....BB...B...BB.....",
            "....LL...L...LL.....",
            "....LL...L...LL.....",
            "...................."
        };

        private static readonly string[] HuskyFrame2 = new string[]
        {
            "..........O...O.....",
            "..OO.....OBL.OBL....",
            ".OLLT....OOOOOOO....",
            ".O..T....OOBOOOB....",
            "..T..OOOOOBLEWBLL...",
            "...TOOOOOOBLLLLLD...",
            "....OBBBBBBLLKKC....",
            "....BBBBLLLLLL......",
            ".....BBLLLLLLL......",
            "......BB....BB......",
            "......LL....LL......",
            "......LL....LL......",
            "....................",
            "...................."
        };

        private static readonly string[] HuskyFrame3 = new string[]
        {
            "....................",
            "..........O...O.....",
            ".OO......OBL.OBL....",
            "OLLT.....OOOOOOO....",
            ".O..T....OOBOOOB....",
            "..T..OOOOOBLEWBLL...",
            "...TOOOOOOBLLLLLD...",
            "....OBBBBBBLLKKC....",
            "....BBBBLLLLLL......",
            ".....BBLLLLLLL......",
            ".....BB..B...BB.....",
            ".....LL..L...LL.....",
            ".....LL..L...LL.....",
            "...................."
        };

        // ==================== CORGI (20x14 — OWN LOAF CORGI SILHOUETTE!) ====================
        // Huge oversized radar ears, golden loaf body, big snowy white neck ruff, fluffy white nub butt, tiny stubby legs!
        private static readonly string[] CorgiFrame0 = new string[]
        {
            "....................",
            "..........B.....B...",
            ".........BAB...BAB..",
            ".........BBBBBBBBB..",
            "..........BBBBBBBB..",
            "..........BBEWBBLL..",
            "....BBBBBBBBBBLLLD..",
            "...LBBBBBBBBBBLLLC..",
            "...LLBBBBBBBBBKKL...",
            "....BBBBLLLLLLLL....",
            ".....LLLLLLLLLL.....",
            ".....LL.LL.LL.LL....",
            ".....LL.LL.LL.LL....",
            "...................."
        };

        private static readonly string[] CorgiFrame1 = new string[]
        {
            "....................",
            "..........B.....B...",
            ".........BAB...BAB..",
            ".........BBBBBBBBB..",
            "..........BBBBBBBB..",
            "..........BBEWBBLL..",
            "....BBBBBBBBBBLLLD..",
            "...LBBBBBBBBBBLLLC..",
            "...LLBBBBBBBBBKKL...",
            "....BBBBLLLLLLLL....",
            ".....LLLLLLLLLL.....",
            "....LL...LL..LL.....",
            "....LL...LL..LL.....",
            "...................."
        };

        private static readonly string[] CorgiFrame2 = new string[]
        {
            "..........B.....B...",
            ".........BAB...BAB..",
            ".........BBBBBBBBB..",
            "..........BBBBBBBB..",
            "..........BBEWBBLL..",
            "....BBBBBBBBBBLLLD..",
            "...LBBBBBBBBBBLLLC..",
            "...LLBBBBBBBBBKKL...",
            "....BBBBLLLLLLLL....",
            ".....LLLLLLLLLL.....",
            ".....LL..LL..LL.....",
            ".....LL..LL..LL.....",
            "....................",
            "...................."
        };

        private static readonly string[] CorgiFrame3 = new string[]
        {
            "....................",
            "..........B.....B...",
            ".........BAB...BAB..",
            ".........BBBBBBBBB..",
            "..........BBBBBBBB..",
            "..........BBEWBBLL..",
            "....BBBBBBBBBBLLLD..",
            "...LBBBBBBBBBBLLLC..",
            "...LLBBBBBBBBBKKL...",
            "....BBBBLLLLLLLL....",
            ".....LLLLLLLLLL.....",
            ".....LL..LL...LL....",
            ".....LL..LL...LL....",
            "...................."
        };

        // ==================== FOX (20x14 — HUGE BUSHY WHITE-TIPPED TAIL & BLACK SOCKS!) ====================
        private static readonly string[] FoxFrame0 = new string[]
        {
            "....................",
            "...........D....D...",
            "..........ABA..ABA..",
            "..........BBBBBBBB..",
            ".WW.......BBBBBBBB..",
            "WWTT......BBEWBBLL..",
            "WTTT..SBBBBBBBBLLLD.",
            ".TTTTBBBBBBBBBBLLL..",
            "..TTTBBBBBBBBBLL....",
            ".....SBBLLLLBBB.....",
            "......BB....BB......",
            "......DD....DD......",
            "......DD....DD......",
            "...................."
        };

        private static readonly string[] FoxFrame1 = new string[]
        {
            "....................",
            "...........D....D...",
            "..........ABA..ABA..",
            "..........BBBBBBBB..",
            "..WW......BBBBBBBB..",
            ".WWTT.....BBEWBBLL..",
            ".WTTT.SBBBBBBBBLLLD.",
            "..TTTBBBBBBBBBBLLL..",
            "...TTBBBBBBBBBLL....",
            ".....SBBLLLLBBB.....",
            ".....BB......BB.....",
            ".....DD......DD.....",
            ".....DD......DD.....",
            "...................."
        };

        private static readonly string[] FoxFrame2 = new string[]
        {
            "...........D....D...",
            "..........ABA..ABA..",
            "..........BBBBBBBB..",
            ".WW.......BBBBBBBB..",
            "WWTT......BBEWBBLL..",
            "WTTT..SBBBBBBBBLLLD.",
            ".TTTTBBBBBBBBBBLLL..",
            "..TTTBBBBBBBBBLL....",
            ".....SBBLLLLBBB.....",
            ".......BB..BB.......",
            ".......DD..DD.......",
            ".......DD..DD.......",
            "....................",
            "...................."
        };

        private static readonly string[] FoxFrame3 = new string[]
        {
            "....................",
            "...........D....D...",
            "..........ABA..ABA..",
            "..........BBBBBBBB..",
            "WW........BBBBBBBB..",
            "WTTT......BBEWBBLL..",
            ".TTTT.SBBBBBBBBLLLD.",
            "..TTTBBBBBBBBBBLLL..",
            "...TTBBBBBBBBBLL....",
            ".....SBBLLLLBBB.....",
            "......BB..B..BB.....",
            "......DD..D..DD.....",
            "......DD..D..DD.....",
            "...................."
        };

        // ==================== BUNNY (20x14 — SUPER TALL UPRIGHT EARS & COTTON TAIL!) ====================
        private static readonly string[] BunnyFrame0 = new string[]
        {
            "..........BA..BA....",
            "..........BA..BA....",
            "..........BA..BA....",
            "..........BA..BA....",
            "..........BB..BB....",
            ".........BBBBBBBB...",
            "........BBBBBEWBBB..",
            "......BBBBBBBBBBCN..",
            "...WWBBBBBBBBBBBB...",
            "..WWWLLLLBBBBBBB....",
            "...WWSSLLLLLLBB.....",
            ".....BBBB...BBB.....",
            "....DDDDD...DDD.....",
            "...................."
        };

        private static readonly string[] BunnyFrame1 = new string[]
        {
            ".........BA..BA.....",
            ".........BA..BA.....",
            "..........BA..BA....",
            "..........BA..BA....",
            "..........BB..BB....",
            ".........BBBBBBBB...",
            "........BBBBBEWBBB..",
            "......BBBBBBBBBBCN..",
            "...WWBBBBBBBBBBBB...",
            "..WWWLLLLBBBBBBB....",
            "...WWSSLLLLLLBB.....",
            "....BBBB.....BBB....",
            "...DDDDD.....DDD....",
            "...................."
        };

        private static readonly string[] BunnyFrame2 = new string[]
        {
            "..........BA..BA....",
            "..........BA..BA....",
            "..........BA..BA....",
            "..........BB..BB....",
            ".........BBBBBBBB...",
            "........BBBBBEWBBB..",
            "......BBBBBBBBBBCN..",
            "...WWBBBBBBBBBBBB...",
            "..WWWLLLLBBBBBBB....",
            "...WWSSLLLLLLBB.....",
            ".....BBBB...BBB.....",
            "....DDDDD...DDD.....",
            "....................",
            "...................."
        };

        private static readonly string[] BunnyFrame3 = new string[]
        {
            "...........BA..BA...",
            "...........BA..BA...",
            "..........BA..BA....",
            "..........BA..BA....",
            "..........BB..BB....",
            ".........BBBBBBBB...",
            "........BBBBBEWBBB..",
            "......BBBBBBBBBBCN..",
            "...WWBBBBBBBBBBBB...",
            "..WWWLLLLBBBBBBB....",
            "...WWSSLLLLLLBB.....",
            "......BBBB..BBB.....",
            ".....DDDDD..DDD.....",
            "...................."
        };

        // ==================== DUCK (20x14 — ROUND HEAD, SLIM NECK, BIG ORANGE BILL, WING & WEBBED FEET!) ====================
        private static readonly string[] DuckFrame0 = new string[]
        {
            "....................",
            "...........LL.......",
            "..........BBBBBB....",
            ".........BBBBEWBB...",
            ".........BBBBBBNNNN.",
            "..TT......BBBCBBNNN.",
            "..TTT.....BBBBBB....",
            "...TTBBBBSSSSBBBB...",
            "....BBBBBLLLLBBBBB..",
            ".....BBBBSSSSBBBB...",
            "......SBBBBBBBBB....",
            "........D....D......",
            ".......DDD..DDD.....",
            "...................."
        };

        private static readonly string[] DuckFrame1 = new string[]
        {
            "....................",
            "...........LL.......",
            "..........BBBBBB....",
            ".........BBBBEWBB...",
            ".........BBBBBBNNNN.",
            ".TT.......BBBCBBNNN.",
            "..TTT.....BBBBBB....",
            "...TTBBBBSSSSBBBB...",
            "....BBBBBLLLLBBBBB..",
            ".....BBBBSSSSBBBB...",
            "......SBBBBBBBBB....",
            ".......D......D.....",
            "......DDD....DDD....",
            "...................."
        };

        private static readonly string[] DuckFrame2 = new string[]
        {
            "...........LL.......",
            "..........BBBBBB....",
            ".........BBBBEWBB...",
            ".........BBBBBBNNNN.",
            "..TT......BBBCBBNNN.",
            "..TTT.....BBBBBB....",
            "...TTBBBBSSSSBBBB...",
            "....BBBBBLLLLBBBBB..",
            ".....BBBBSSSSBBBB...",
            "......SBBBBBBBBB....",
            "........D...D.......",
            ".......DDD.DDD......",
            "....................",
            "...................."
        };

        private static readonly string[] DuckFrame3 = new string[]
        {
            "....................",
            "...........LL.......",
            "..........BBBBBB....",
            ".........BBBBEWBB...",
            ".........BBBBBBNNNN.",
            "...TT.....BBBCBBNNN.",
            "..TTT.....BBBBBB....",
            "...TTBBBBSSSSBBBB...",
            "....BBBBBLLLLBBBBB..",
            ".....BBBBSSSSBBBB...",
            "......SBBBBBBBBB....",
            ".........D..D.......",
            "........DDD.DDD.....",
            "...................."
        };

        // ==================== CHRISTMAS TREE (11x14) ====================
        private static readonly string[] TreeSprite = new string[]
        {
            ".....*.....",
            "....***....",
            ".....G.....",
            "....G1G....",
            "...GHGHG...",
            "..SGG2GGS..",
            "...G3GGG...",
            "..GHGGGHG..",
            ".SGG4G1GGS.",
            "..GG2GG3G..",
            ".GHGG4GGHG.",
            "SGGG1G2GGGS",
            ".RR..W..YY.",
            ".RY..W..YR."
        };

        private static readonly string[] HeartSprite = new string[]
        {
            ".H.H.",
            "HHHHH",
            "HHHHH",
            ".HHH.",
            "..H.."
        };

        private static readonly string[] ZSprite = new string[]
        {
            "ZZZ",
            "..Z",
            ".Z.",
            "ZZZ"
        };

        private struct PigPalette
        {
            public RgbColor Body;
            public RgbColor Light;
            public RgbColor Shadow;
            public RgbColor Outline;
            public RgbColor Snout;
            public RgbColor Dark;
            public RgbColor Eye;
            public RgbColor White;
            public RgbColor Cheek;
            public RgbColor Tail;
            public RgbColor Accent;
            public RgbColor Extra;
        }

        private static PigPalette GetPalette(PigCharacter ch)
        {
            PigPalette p = new PigPalette();
            p.White = new RgbColor(252, 254, 255);
            p.Outline = new RgbColor(44, 48, 62);
            switch (ch)
            {
                case PigCharacter.Boar:
                    p.Body = new RgbColor(156, 102, 68);
                    p.Light = new RgbColor(186, 132, 92);
                    p.Shadow = new RgbColor(108, 66, 42);
                    p.Snout = new RgbColor(214, 152, 138);
                    p.Dark = new RgbColor(58, 36, 26);
                    p.Eye = new RgbColor(30, 22, 18);
                    p.Cheek = new RgbColor(235, 132, 132);
                    p.Tail = new RgbColor(115, 72, 46);
                    p.Accent = new RgbColor(74, 46, 32);
                    p.Extra = new RgbColor(250, 246, 232);
                    break;
                case PigCharacter.Cyber:
                    p.Body = new RgbColor(216, 106, 168);
                    p.Light = new RgbColor(246, 150, 204);
                    p.Shadow = new RgbColor(124, 52, 114);
                    p.Snout = new RgbColor(248, 174, 214);
                    p.Dark = new RgbColor(110, 238, 255);
                    p.Eye = new RgbColor(0, 240, 255);
                    p.Cheek = new RgbColor(188, 102, 255);
                    p.Tail = new RgbColor(0, 235, 255);
                    p.Accent = new RgbColor(138, 72, 245);
                    p.Extra = new RgbColor(220, 255, 255);
                    break;
                case PigCharacter.Goldie:
                    p.Body = new RgbColor(245, 194, 56);
                    p.Light = new RgbColor(255, 232, 128);
                    p.Shadow = new RgbColor(196, 138, 24);
                    p.Snout = new RgbColor(255, 216, 104);
                    p.Dark = new RgbColor(120, 74, 14);
                    p.Eye = new RgbColor(48, 30, 10);
                    p.Cheek = new RgbColor(255, 142, 124);
                    p.Tail = new RgbColor(225, 166, 36);
                    p.Accent = new RgbColor(92, 56, 12);
                    p.Extra = new RgbColor(255, 255, 240);
                    break;
                case PigCharacter.Ginger:
                    p.Body = new RgbColor(246, 148, 58);
                    p.Light = new RgbColor(255, 238, 214);
                    p.Shadow = new RgbColor(196, 92, 28);
                    p.Snout = new RgbColor(255, 142, 162);
                    p.Dark = new RgbColor(255, 236, 214);
                    p.Eye = new RgbColor(42, 212, 118); // bright emerald cat eye
                    p.Cheek = new RgbColor(255, 132, 152);
                    p.Tail = new RgbColor(232, 122, 40);
                    p.Accent = new RgbColor(255, 170, 188); // pink inner ears
                    p.Extra = new RgbColor(255, 248, 236);
                    break;
                case PigCharacter.Tuxedo:
                    p.Body = new RgbColor(44, 48, 62);
                    p.Light = new RgbColor(246, 250, 255);
                    p.Shadow = new RgbColor(24, 28, 38);
                    p.Snout = new RgbColor(255, 148, 174);
                    p.Dark = new RgbColor(246, 250, 255);
                    p.Eye = new RgbColor(255, 212, 64); // golden amber cat eye
                    p.Cheek = new RgbColor(255, 136, 168);
                    p.Tail = new RgbColor(56, 62, 80);
                    p.Accent = new RgbColor(244, 154, 178);
                    p.Extra = new RgbColor(255, 255, 255);
                    break;
                case PigCharacter.Corgi:
                    p.Body = new RgbColor(238, 154, 62);
                    p.Light = new RgbColor(252, 248, 240);
                    p.Shadow = new RgbColor(186, 108, 36);
                    p.Snout = new RgbColor(252, 248, 240);
                    p.Dark = new RgbColor(36, 26, 22);
                    p.Eye = new RgbColor(32, 22, 18);
                    p.Cheek = new RgbColor(255, 118, 146); // cute pink tongue
                    p.Tail = new RgbColor(252, 248, 240);
                    p.Accent = new RgbColor(252, 176, 168); // pink inside big radar ears
                    p.Extra = new RgbColor(236, 62, 76); // bright red collar
                    break;
                case PigCharacter.Husky:
                    p.Body = new RgbColor(126, 142, 166); // silver-grey coat
                    p.Light = new RgbColor(246, 250, 255); // snowy white mask, ruff & paws
                    p.Shadow = new RgbColor(74, 84, 104);
                    p.Outline = new RgbColor(48, 56, 74); // iconic dark charcoal husky cap & back saddle
                    p.Snout = new RgbColor(246, 250, 255);
                    p.Dark = new RgbColor(26, 30, 40); // black wet nose
                    p.Eye = new RgbColor(64, 218, 255); // unmistakable icy husky blue eye
                    p.Cheek = new RgbColor(255, 124, 152); // pink happy tongue
                    p.Tail = new RgbColor(112, 126, 150);
                    p.Accent = new RgbColor(214, 224, 240);
                    p.Extra = new RgbColor(56, 192, 255); // bright sky-blue collar
                    break;
                case PigCharacter.Fox:
                    p.Body = new RgbColor(238, 110, 38);
                    p.Light = new RgbColor(254, 248, 240);
                    p.Shadow = new RgbColor(184, 70, 22);
                    p.Snout = new RgbColor(254, 248, 240);
                    p.Dark = new RgbColor(34, 30, 36); // black ear tips, black nose & black socks
                    p.Eye = new RgbColor(28, 24, 28);
                    p.Cheek = new RgbColor(255, 142, 128);
                    p.Tail = new RgbColor(238, 110, 38);
                    p.Accent = new RgbColor(255, 224, 198);
                    p.Extra = new RgbColor(255, 255, 255);
                    break;
                case PigCharacter.Bunny:
                    p.Body = new RgbColor(240, 245, 255);
                    p.Light = new RgbColor(255, 255, 255);
                    p.Shadow = new RgbColor(196, 208, 228);
                    p.Snout = new RgbColor(255, 128, 162); // pink bunny nose
                    p.Dark = new RgbColor(220, 228, 244); // soft grey-white hind paws
                    p.Eye = new RgbColor(40, 30, 48);
                    p.Cheek = new RgbColor(255, 152, 184);
                    p.Tail = new RgbColor(255, 255, 255);
                    p.Accent = new RgbColor(255, 164, 194); // pink inside tall ears
                    p.Extra = new RgbColor(255, 224, 236);
                    break;
                case PigCharacter.Duck:
                    p.Body = new RgbColor(255, 214, 54);
                    p.Light = new RgbColor(255, 240, 134);
                    p.Shadow = new RgbColor(224, 166, 22);
                    p.Snout = new RgbColor(255, 124, 30); // bright orange duck bill
                    p.Dark = new RgbColor(255, 120, 28); // bright orange webbed feet
                    p.Eye = new RgbColor(30, 24, 20);
                    p.Cheek = new RgbColor(255, 126, 132);
                    p.Tail = new RgbColor(255, 226, 86);
                    p.Accent = new RgbColor(255, 164, 48);
                    p.Extra = new RgbColor(255, 250, 210);
                    break;
                default: // Pinky & Family
                    p.Body = new RgbColor(255, 162, 188);
                    p.Light = new RgbColor(255, 198, 214);
                    p.Shadow = new RgbColor(224, 118, 148);
                    p.Snout = new RgbColor(255, 128, 162);
                    p.Dark = new RgbColor(112, 58, 76);
                    p.Eye = new RgbColor(40, 28, 36);
                    p.Cheek = new RgbColor(255, 98, 136);
                    p.Tail = new RgbColor(246, 132, 166);
                    p.Accent = new RgbColor(255, 120, 156);
                    p.Extra = new RgbColor(255, 232, 240);
                    break;
            }
            return p;
        }

        public static PigMood ComputeMood(float cpu, float gpu, bool isPetted)
        {
            if (isPetted) return PigMood.Happy;
            float load = Math.Max(cpu, gpu);
            if (load >= 80f) return PigMood.Turbo;
            if (load >= 50f) return PigMood.Sprint;
            if (load >= 15f) return PigMood.Trot;
            return PigMood.Chill;
        }

        public static string GetMoodLabel(PigMood mood)
        {
            return GetMoodLabel(mood, Localization.Get("en"));
        }

        public static string GetMoodLabel(PigMood mood, LangPack lp)
        {
            if (lp == null) lp = Localization.Get("en");
            switch (mood)
            {
                case PigMood.Happy: return lp.MoodHappy;
                case PigMood.Turbo: return lp.MoodTurbo;
                case PigMood.Sprint: return lp.MoodSprint;
                case PigMood.Trot: return lp.MoodTrot;
                default: return lp.MoodChill;
            }
        }

        public static string GetStatusQuip(PigCharacter ch, PigMood mood, TelemetrySnapshot t, bool newYearMode, LangPack lp, int oinkCount)
        {
            if (lp == null) return GetStatusQuip(ch, mood, t, newYearMode);
            if (mood == PigMood.Happy)
            {
                if (lp.PetQuips != null && lp.PetQuips.Length > 0)
                {
                    int idx = Math.Abs(oinkCount) % lp.PetQuips.Length;
                    return lp.PetQuips[idx];
                }
                if (ch == PigCharacter.Ginger || ch == PigCharacter.Tuxedo) return lp.QuipHappyCat;
                if (ch == PigCharacter.Corgi || ch == PigCharacter.Husky) return lp.QuipHappyDog;
                if (ch == PigCharacter.Fox || ch == PigCharacter.Bunny || ch == PigCharacter.Duck) return lp.QuipHappyFriend;
                return lp.QuipHappyPig;
            }
            if (mood == PigMood.Turbo) return string.Format(lp.QuipTurboFmt, t.CpuPct, t.GpuPct);
            if (t.RamPct >= 88f) return string.Format(lp.QuipRamFmt, t.RamUsedGb);
            if (mood == PigMood.Sprint) return lp.QuipSprint;
            if (newYearMode && mood == PigMood.Chill) return lp.QuipNewYear;
            if (t.VpnUp) return string.Format(lp.QuipVpnFmt, string.IsNullOrEmpty(t.VpnCountry) ? (string.IsNullOrEmpty(t.VpnName) ? "WG" : t.VpnName) : t.VpnCountry);
            if (mood == PigMood.Trot) return lp.QuipTrot;
            return lp.QuipChill;
        }

        public static string GetStatusQuip(PigCharacter ch, PigMood mood, TelemetrySnapshot t, bool newYearMode, LangPack lp)
        {
            return GetStatusQuip(ch, mood, t, newYearMode, lp, 0);
        }

        public static string GetStatusQuip(PigCharacter ch, PigMood mood, TelemetrySnapshot t, bool newYearMode)
        {
            return GetStatusQuip(ch, mood, t, newYearMode, Localization.Get("en"), 0);
        }

        public static int GetLogicalWidth(PigCharacter ch)
        {
            return ch == PigCharacter.Family ? 29 : 20;
        }

        public static int GetLogicalHeight()
        {
            return 15;
        }

        public static int GetTreeLogicalWidth()
        {
            return 11;
        }

        public delegate void PlotRectFn(int x, int y, int w, int h, RgbColor c, int alpha);

        public static void DrawChristmasTree(PlotRectFn plot, int originX, int originY, int pixelScale, int animTick)
        {
            RgbColor pine = new RgbColor(28, 128, 72);
            RgbColor needleHi = new RgbColor(54, 178, 98);
            RgbColor snow = new RgbColor(238, 248, 255);
            RgbColor trunk = new RgbColor(138, 84, 44);
            RgbColor giftRed = new RgbColor(236, 62, 78);
            RgbColor giftGold = new RgbColor(255, 206, 64);

            bool starBright = ((animTick / 3) % 2) == 0;
            RgbColor starCol = starBright ? new RgbColor(255, 240, 118) : new RgbColor(255, 198, 48);

            plot(originX + 1 * pixelScale, originY + 14 * pixelScale, 9 * pixelScale, Math.Max(1, pixelScale / 2), new RgbColor(0, 0, 0), 70);

            int phase = (animTick / 4) % 4;
            for (int r = 0; r < TreeSprite.Length; r++)
            {
                string row = TreeSprite[r];
                for (int c = 0; c < row.Length; c++)
                {
                    char ch = row[c];
                    if (ch == '.') continue;
                    RgbColor col = pine;
                    switch (ch)
                    {
                        case '*': col = starCol; break;
                        case 'G': col = pine; break;
                        case 'H': col = needleHi; break;
                        case 'S': col = snow; break;
                        case 'W': col = trunk; break;
                        case 'R': col = giftRed; break;
                        case 'Y': col = giftGold; break;
                        case '1': col = (phase == 0 || phase == 2) ? new RgbColor(255, 86, 102) : new RgbColor(186, 46, 64); break;
                        case '2': col = (phase == 1 || phase == 3) ? new RgbColor(92, 226, 255) : new RgbColor(46, 142, 186); break;
                        case '3': col = (phase == 0 || phase == 3) ? new RgbColor(255, 222, 82) : new RgbColor(196, 146, 36); break;
                        case '4': col = (phase == 1 || phase == 2) ? new RgbColor(255, 134, 214) : new RgbColor(180, 74, 152); break;
                    }
                    plot(originX + c * pixelScale, originY + (r + 1) * pixelScale, pixelScale, pixelScale, col, 255);
                }
            }

            if (starBright)
            {
                plot(originX + 5 * pixelScale, originY + 2 * pixelScale, pixelScale, pixelScale, new RgbColor(255, 255, 232), 255);
            }
        }

        private static string[][] GetFramesForCharacter(PigCharacter ch)
        {
            switch (ch)
            {
                case PigCharacter.Ginger:
                case PigCharacter.Tuxedo:
                    return new string[][] { CatFrame0, CatFrame1, CatFrame2, CatFrame3 };
                case PigCharacter.Corgi:
                    return new string[][] { CorgiFrame0, CorgiFrame1, CorgiFrame2, CorgiFrame3 };
                case PigCharacter.Husky:
                    return new string[][] { HuskyFrame0, HuskyFrame1, HuskyFrame2, HuskyFrame3 };
                case PigCharacter.Fox:
                    return new string[][] { FoxFrame0, FoxFrame1, FoxFrame2, FoxFrame3 };
                case PigCharacter.Bunny:
                    return new string[][] { BunnyFrame0, BunnyFrame1, BunnyFrame2, BunnyFrame3 };
                case PigCharacter.Duck:
                    return new string[][] { DuckFrame0, DuckFrame1, DuckFrame2, DuckFrame3 };
                default:
                    return new string[][] { PigFrame0, PigFrame1, PigFrame2, PigFrame3 };
            }
        }

        public static void DrawPig(
            PlotRectFn plot,
            int originX,
            int originY,
            int pixelScale,
            PigCharacter character,
            PigMood mood,
            int animTick,
            bool isPetted,
            int petPhase)
        {
            DrawPig(plot, originX, originY, pixelScale, character, mood, animTick, isPetted, petPhase, false);
        }

        public static void DrawPig(
            PlotRectFn plot,
            int originX,
            int originY,
            int pixelScale,
            PigCharacter character,
            PigMood mood,
            int animTick,
            bool isPetted,
            int petPhase,
            bool santaHat)
        {
            PigPalette pal = GetPalette(character);

            int frameIdx = 0;
            int hopPx = 0;
            bool blink = false;

            if (isPetted)
            {
                frameIdx = (animTick % 2 == 0) ? 2 : 0;
                hopPx = (animTick % 2 == 0) ? -1 : 0;
            }
            else
            {
                switch (mood)
                {
                    case PigMood.Chill:
                        frameIdx = ((animTick / 6) % 2 == 0) ? 0 : 3;
                        blink = (animTick % 24) == 22 || (animTick % 24) == 23;
                        break;
                    case PigMood.Trot:
                        frameIdx = animTick % 4;
                        if (character == PigCharacter.Bunny && frameIdx == 2) hopPx = -1;
                        break;
                    case PigMood.Sprint:
                        frameIdx = (animTick % 4);
                        hopPx = (frameIdx == 2) ? -1 : 0;
                        break;
                    case PigMood.Turbo:
                        frameIdx = (animTick % 4);
                        hopPx = (frameIdx == 2 || frameIdx == 0) ? -1 : 0;
                        break;
                }
            }

            string[][] frames = GetFramesForCharacter(character);
            string[] sprite = frames[frameIdx % frames.Length];

            int pigOffsetX = (character == PigCharacter.Family) ? 9 : 0;
            int baseY = originY + (1 + hopPx) * pixelScale;

            // Ground shadow
            int shadowY = originY + 14 * pixelScale;
            plot(originX + (pigOffsetX + 5) * pixelScale, shadowY, 11 * pixelScale, Math.Max(1, pixelScale / 2), new RgbColor(0, 0, 0), 75);

            // Draw main pet
            DrawSpriteGrid(plot, sprite, originX + pigOffsetX * pixelScale, baseY, pixelScale, pal, blink, isPetted);

            // Character-specific extra pixel flair!
            if (character == PigCharacter.Boar)
            {
                plot(originX + (pigOffsetX + 17) * pixelScale, baseY + 9 * pixelScale, pixelScale, pixelScale, pal.Extra, 255);
                plot(originX + (pigOffsetX + 18) * pixelScale, baseY + 8 * pixelScale, pixelScale, pixelScale, pal.Extra, 255);
                plot(originX + (pigOffsetX + 8) * pixelScale, baseY + 4 * pixelScale, 4 * pixelScale, pixelScale, pal.Accent, 255);
            }
            else if (character == PigCharacter.Cyber)
            {
                plot(originX + (pigOffsetX + 13) * pixelScale, baseY + 7 * pixelScale, 4 * pixelScale, pixelScale, pal.Eye, 255);
                int glintX = 13 + (animTick % 4);
                plot(originX + (pigOffsetX + glintX) * pixelScale, baseY + 7 * pixelScale, pixelScale, pixelScale, pal.Extra, 255);
            }
            else if (character == PigCharacter.Goldie)
            {
                plot(originX + (pigOffsetX + 9) * pixelScale, baseY + 5 * pixelScale, 4 * pixelScale, pixelScale, pal.Accent, 255);
                if ((animTick % 8) < 3)
                {
                    int sx = (animTick % 2 == 0) ? 8 : 13;
                    int sy = (animTick % 2 == 0) ? 3 : 4;
                    plot(originX + (pigOffsetX + sx) * pixelScale, baseY + sy * pixelScale, pixelScale, pixelScale, pal.Extra, 235);
                }
            }
            else if (character == PigCharacter.Family)
            {
                int miniHop = ((animTick + 1) % 2 == 0) ? -1 : 0;
                if (mood == PigMood.Chill && !isPetted) miniHop = 0;
                string[] mini = ((animTick % 2) == 0) ? MiniPig0 : MiniPig1;
                int miniY = originY + (6 + miniHop) * pixelScale;
                plot(originX + 2 * pixelScale, shadowY, 5 * pixelScale, Math.Max(1, pixelScale / 2), new RgbColor(0, 0, 0), 65);
                DrawSpriteGrid(plot, mini, originX, miniY, pixelScale, pal, blink, isPetted);
            }

            // Festive Santa hat tuned per species!
            if (santaHat)
            {
                int hatX = pigOffsetX + 11;
                int hatY = 1;
                if (character == PigCharacter.Ginger || character == PigCharacter.Tuxedo) { hatX = pigOffsetX + 12; hatY = 1; }
                else if (character == PigCharacter.Husky) { hatX = pigOffsetX + 11; hatY = 1; }
                else if (character == PigCharacter.Corgi) { hatX = pigOffsetX + 11; hatY = 1; }
                else if (character == PigCharacter.Fox) { hatX = pigOffsetX + 11; hatY = 1; }
                else if (character == PigCharacter.Bunny) { hatX = pigOffsetX + 10; hatY = 3; }
                else if (character == PigCharacter.Duck) { hatX = pigOffsetX + 10; hatY = 0; }
                else { hatX = pigOffsetX + 11; hatY = 2; }

                if (frameIdx == 2) hatY = Math.Max(0, hatY - 1);
                RgbColor hatRed = new RgbColor(232, 46, 64);
                RgbColor hatWhite = new RgbColor(250, 252, 255);
                plot(originX + hatX * pixelScale, baseY + (hatY + 1) * pixelScale, 5 * pixelScale, pixelScale, hatWhite, 255);
                plot(originX + (hatX + 1) * pixelScale, baseY + hatY * pixelScale, 3 * pixelScale, pixelScale, hatRed, 255);
                plot(originX + (hatX + 1) * pixelScale, baseY + Math.Max(-1, hatY - 1) * pixelScale, 2 * pixelScale, pixelScale, hatRed, 255);
                int pomY = Math.Max(-1, hatY - 1 + ((animTick / 4) % 2 == 0 ? 0 : 1));
                plot(originX + Math.Max(0, hatX - 1) * pixelScale, baseY + pomY * pixelScale, pixelScale, pixelScale, hatWhite, 255);
            }

            // Dynamic mood particles
            if (isPetted)
            {
                int hy = originY + Math.Max(0, 2 - (petPhase % 4)) * pixelScale;
                int hx = originX + (pigOffsetX + 12) * pixelScale;
                RgbColor heartCol = new RgbColor(255, 86, 138);
                int hs = Math.Max(1, pixelScale - 1);
                for (int r = 0; r < HeartSprite.Length; r++)
                {
                    for (int c = 0; c < HeartSprite[r].Length; c++)
                    {
                        if (HeartSprite[r][c] == 'H')
                        {
                            plot(hx + c * hs, hy + r * hs, hs, hs, heartCol, 240);
                        }
                    }
                }
            }
            else if (mood == PigMood.Turbo)
            {
                int fx = originX + (pigOffsetX + 0) * pixelScale;
                int fy = originY + (7 + (animTick % 2)) * pixelScale;
                plot(fx, fy, pixelScale, pixelScale, new RgbColor(255, 118, 48), 235);
                plot(fx + pixelScale, fy + pixelScale, pixelScale, pixelScale, new RgbColor(255, 212, 72), 210);
            }
            else if (mood == PigMood.Sprint)
            {
                int dx = originX + (pigOffsetX + 2 - (animTick % 2)) * pixelScale;
                plot(dx, originY + 12 * pixelScale, pixelScale, pixelScale, new RgbColor(200, 206, 216), 150);
            }
            else if (mood == PigMood.Chill && (animTick % 16) < 8)
            {
                int zx = originX + (pigOffsetX + 15) * pixelScale;
                int zy = originY + (1 - ((animTick / 4) % 2)) * pixelScale;
                RgbColor zc = new RgbColor(168, 210, 255);
                int zs = Math.Max(1, pixelScale - 1);
                for (int r = 0; r < ZSprite.Length; r++)
                    for (int c = 0; c < ZSprite[r].Length; c++)
                        if (ZSprite[r][c] == 'Z')
                            plot(zx + c * zs, zy + r * zs, zs, zs, zc, 190);
            }
        }

        private static void DrawSpriteGrid(
            PlotRectFn plot,
            string[] grid,
            int ox,
            int oy,
            int s,
            PigPalette pal,
            bool blink,
            bool happy)
        {
            for (int r = 0; r < grid.Length; r++)
            {
                string row = grid[r];
                for (int c = 0; c < row.Length; c++)
                {
                    char chPix = row[c];
                    if (chPix == '.') continue;

                    RgbColor col = pal.Body;
                    switch (chPix)
                    {
                        case 'B': col = pal.Body; break;
                        case 'L': col = pal.Light; break;
                        case 'S': col = pal.Shadow; break;
                        case 'O': col = pal.Outline; break;
                        case 'N': col = pal.Snout; break;
                        case 'D': col = pal.Dark; break;
                        case 'W': col = pal.White; break;
                        case 'C': col = pal.Cheek; break;
                        case 'T': col = pal.Tail; break;
                        case 'A': col = pal.Accent; break;
                        case 'K': col = pal.Extra; break;
                        case 'E':
                            if (happy) col = pal.Cheek;
                            else if (blink) col = pal.Body;
                            else col = pal.Eye;
                            break;
                    }
                    plot(ox + c * s, oy + r * s, s, s, col, 255);
                }
            }
        }

        public static Icon CreateTrayIcon(PigCharacter ch)
        {
            using (Bitmap bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    PlotRectFn plot = delegate(int x, int y, int w, int h, RgbColor c, int a)
                    {
                        using (SolidBrush br = new SolidBrush(Color.FromArgb(a, c.R, c.G, c.B)))
                        {
                            g.FillRectangle(br, x, y, w, h);
                        }
                    };
                    DrawPig(plot, -4, 2, 2, ch == PigCharacter.Family ? PigCharacter.Pinky : ch, PigMood.Trot, 0, false, 0, false);
                }
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    Icon tmp = Icon.FromHandle(hIcon);
                    return (Icon)tmp.Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }
}
