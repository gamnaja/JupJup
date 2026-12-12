using System.Collections;
using System.IO;
using System.Text;

namespace JupJup.Tests {
    public static class StoryboardTests {
        // Three sheets of 3x3 tiles, 18 s per sheet (2 s per tile), plus a smaller set that must lose.
        private const string Sample = @"{""formats"":[
            {""format_id"":""sb1"",""ext"":""mhtml"",""protocol"":""mhtml"",""format_note"":""storyboard"",""vcodec"":""none"",""acodec"":""none"",
             ""width"":80,""height"":45,""rows"":10,""columns"":10,""fragments"":[{""url"":""https://example.invalid/s1"",""duration"":54}]},
            {""format_id"":""sb0"",""ext"":""mhtml"",""protocol"":""mhtml"",""format_note"":""storyboard"",""vcodec"":""none"",""acodec"":""none"",
             ""width"":160,""height"":90,""rows"":3,""columns"":3,""fragments"":[
               {""url"":""https://example.invalid/a"",""duration"":18},{""url"":""https://example.invalid/b"",""duration"":18},{""url"":""https://example.invalid/c"",""duration"":18}]},
            {""format_id"":""18"",""ext"":""mp4"",""protocol"":""https"",""vcodec"":""avc1.42001E"",""acodec"":""mp4a.40.2"",""width"":640,""height"":360,""url"":""https://example.invalid/v360""},
            {""format_id"":""17"",""ext"":""3gp"",""protocol"":""https"",""vcodec"":""mp4v.20.3"",""acodec"":""mp4a.40.2"",""width"":176,""height"":144,""url"":""https://example.invalid/v144""},
            {""format_id"":""x240"",""ext"":""mp4"",""protocol"":""https"",""vcodec"":""avc1.4d4015"",""acodec"":""mp4a.40.2"",""width"":426,""height"":240,""url"":""https://example.invalid/v240""},
            {""format_id"":""hls"",""ext"":""mp4"",""protocol"":""m3u8_native"",""vcodec"":""avc1.4d401e"",""acodec"":""mp4a.40.2"",""width"":640,""height"":360,""url"":""https://example.invalid/hls""},
            {""format_id"":""134"",""ext"":""mp4"",""protocol"":""https"",""vcodec"":""avc1.4d401e"",""acodec"":""none"",""width"":640,""height"":360,""url"":""https://example.invalid/vonly""}
        ]}";

        private static ArrayList Formats(string json) { return Json.Arr(Json.Parse(json), "formats"); }

        private static void Tile(Storyboard sb, double t, int sheet, int col, int row) {
            var tile = sb.TileAt(t);
            Check.Equal(sheet + "," + col + "," + row, tile.Sheet + "," + tile.Column + "," + tile.Row, "tile at " + t);
        }

        public static void Storyboard_PicksLargestSet() {
            var sb = Storyboard.FromFormats(Formats(Sample));
            Check.True(sb != null, "found");
            Check.Equal(160, sb.TileWidth, "tile width");
            Check.Equal(90, sb.TileHeight, "tile height");
            Check.Equal(3, sb.Sheets.Count, "sheets");
            Check.Equal(18.0, sb.Sheets[1].Start, "second sheet start");
            Check.Equal("https://example.invalid/b", sb.Sheets[1].Url, "second sheet url");
        }

        public static void Storyboard_TileAt() {
            var sb = Storyboard.FromFormats(Formats(Sample));
            Tile(sb, 0, 0, 0, 0);
            Tile(sb, 19, 1, 0, 0);
            Tile(sb, 23, 1, 2, 0);
            Tile(sb, 35.9, 1, 2, 2);
            Tile(sb, 999, 2, 2, 2);
            Tile(sb, -4, 0, 0, 0);
        }

        public static void Storyboard_NoneInFixture() {
            string json = File.ReadAllText(Path.Combine("tests", Path.Combine("fixtures", "mv.json")), Encoding.UTF8);
            Check.True(Storyboard.FromFormats(Formats(json)) == null, "fixture storyboards have no fragments");
            Check.True(Storyboard.FromFormats(new ArrayList()) == null, "empty");
        }

        public static void PreviewStream_PicksMuxedH264Near360() {
            Check.Equal("https://example.invalid/v360", Probe.PreviewStreamUrl(Formats(Sample)), "360p muxed");
        }

        public static void PreviewStream_NoneWhenOnlySeparateStreams() {
            string json = File.ReadAllText(Path.Combine("tests", Path.Combine("fixtures", "mv.json")), Encoding.UTF8);
            Check.True(Probe.PreviewStreamUrl(Formats(json)) == null, "fixture has no muxed format");
        }

        public static void FromYtDlpJson_FillsPreviewAndStoryboard() {
            string json = Sample.Replace(@"{""formats"":[", @"{""id"":""SAMPLE00001"",""title"":""t"",""duration"":54,""formats"":[");
            var info = Probe.FromYtDlpJson(json, "https://www.youtube.com/watch?v=SAMPLE00001");
            Check.Equal("https://example.invalid/v360", info.PreviewUrl, "preview url");
            Check.True(info.Storyboard != null && info.Storyboard.Sheets.Count == 3, "storyboard");
        }
    }
}
