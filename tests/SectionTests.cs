namespace JupJup.Tests {
    public static class SectionTests {
        private static void Is(double start, double end, SectionRange r, string what) {
            Check.Equal(start, r.Start, what + " start");
            Check.Equal(end, r.End, what + " end");
        }

        public static void Clamp_KeepsInsideVideo() {
            Is(0, 300, Section.Clamp(-5, 500, 300, true), "outside");
        }

        public static void Clamp_EndBeforeStart_MovesTheOtherHandle() {
            Is(100, 101, Section.Clamp(100, 50, 300, true), "keep start");
            Is(49, 50, Section.Clamp(100, 50, 300, false), "keep end");
        }

        public static void Clamp_AtTheEnd_KeepsOneSecond() {
            Is(299, 300, Section.Clamp(299.8, 300, 300, true), "near end");
            Is(0, 1, Section.Clamp(0, 0, 300, false), "near start");
        }

        public static void IsWhole_Tolerance() {
            Check.True(Section.IsWhole(new SectionRange { Start = 0, End = 300 }, 300), "whole");
            Check.True(Section.IsWhole(new SectionRange { Start = 0.1, End = 299.9 }, 300), "within 0.25s");
            Check.True(!Section.IsWhole(new SectionRange { Start = 0, End = 299.5 }, 300), "cut end");
            Check.True(Section.IsWhole(null, 300), "no section = whole video");
        }
    
        public static void PreviewParts_ShortPart_PlaysWhole() {
            var parts = Section.PreviewParts(new SectionRange { Start = 10, End = 50 });
            Check.Equal(1, parts.Count, "one part");
            Is(10, 50, parts[0], "whole");
        }

        public static void PreviewParts_LongPart_PlaysHeadThenTail() {
            var parts = Section.PreviewParts(new SectionRange { Start = 65, End = 150 });
            Check.Equal(2, parts.Count, "two parts");
            Is(65, 80, parts[0], "head");
            Is(135, 150, parts[1], "tail");
        }

        public static void Snap_WholeSecondsButKeepsTheVeryEnd() {
            Check.Equal(66.0, Section.Snap(65.6, 754.3), "rounded");
            Check.Equal(0.0, Section.Snap(0.4, 754.3), "start");
            Check.Equal(754.3, Section.Snap(754.0, 754.3), "end of video stays");
        }
    }
}
