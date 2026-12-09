using System.Text;

namespace JupJup.Tests {
    public static class NamingTests {
        public static void VideoName_Format() {
            Check.Equal("Sample video [SAMPLE00001] [1920x1080 AV1].mp4",
                Naming.VideoName("Sample video", "SAMPLE00001", 1920, 1080, "AV1", "mp4"), "video name");
        }

        public static void VideoName_StripsIllegalAndTrims95Bytes() {
            Check.Equal("a_b_c_", Naming.SafeTitle("a:b/c?"), "illegal chars");
            string trimmed = Naming.SafeTitle(new string('가', 60));
            Check.True(Encoding.UTF8.GetByteCount(trimmed) <= 95, "<=95 bytes");
            Check.Equal(new string('가', 31), trimmed, "whole chars (31 x 3 bytes = 93)");
            Check.Equal("x", Naming.SafeTitle("x. . "), "trailing dots/spaces");
            Check.Equal("_", Naming.SafeTitle(""), "empty title");
        }

        public static void AudioName_Format() {
            Check.Equal("t [id1] [Opus].opus", Naming.AudioName("t", "id1", "Opus", "opus"), "audio name");
        }

        public static void ImageName_Pads() {
            Check.Equal("SAMPLEPOST1_02.jpg", Naming.ImageName("SAMPLEPOST1", 2, "jpg"), "padded");
            Check.Equal("a_b_12.png", Naming.ImageName("a/b", 12, "png"), "safe id");
        }
    }
}
