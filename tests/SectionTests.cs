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
    }
}
