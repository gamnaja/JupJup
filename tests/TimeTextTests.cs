namespace JupJup.Tests {
    public static class TimeTextTests {
        private static double Parsed(string text) {
            double s;
            Check.True(TimeText.TryParse(text, out s), "parses '" + text + "'");
            return s;
        }

        public static void TryParse_AcceptsSecondsMinutesHours() {
            Check.Equal(75.0, Parsed("75"), "seconds");
            Check.Equal(75.0, Parsed("1:15"), "m:ss");
            Check.Equal(3723.0, Parsed("1:02:03"), "h:mm:ss");
            Check.Equal(75.5, Parsed("1:15.5"), "decimal");
            Check.Equal(5.0, Parsed(" 0:05 "), "spaces");
        }

        public static void TryParse_RejectsBadText() {
            double s;
            foreach (var bad in new[] { "", "a", "1:75", "-3", "1:2:3:4", null, "1::2", ":5" })
                Check.True(!TimeText.TryParse(bad, out s), "rejects '" + bad + "'");
        }

        public static void Format_MinutesOrHours() {
            Check.Equal("1:15", TimeText.Format(75), "m:ss");
            Check.Equal("1:02:03", TimeText.Format(3723), "h:mm:ss");
            Check.Equal("0:05", TimeText.Format(5.9), "floors");
            Check.Equal("0:00", TimeText.Format(-1), "never negative");
        }

        public static void FileTag_NoColons() {
            Check.Equal("1m05s-2m30s", TimeText.FileTag(65, 150), "minutes");
            Check.Equal("1h02m03s-1h03m20s", TimeText.FileTag(3723, 3800), "hours");
            Check.Equal("0m00s-0m09s", TimeText.FileTag(0, 9.7), "floors");
        }

        public static void SectionArg_InvariantCulture() {
            var old = System.Threading.Thread.CurrentThread.CurrentCulture;
            try {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                Check.Equal("*65.25-150", TimeText.SectionArg(65.25, 150), "dot decimal");
            } finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        }
    }
}
