using System;
using System.Collections;
using System.Collections.Generic;

namespace JupJup {
    internal sealed class StoryboardSheet {
        public string Url;
        public double Start;      // seconds
        public double Duration;
    }

    internal struct StoryboardTile { public int Sheet, Column, Row; }

    /// <summary>YouTube's seek-preview images: sheets of Columns x Rows tiles, each sheet covering Duration seconds.</summary>
    internal sealed class Storyboard {
        public int Columns, Rows, TileWidth, TileHeight;
        public double Interval;   // seconds per tile, the same on every sheet (the last sheet is only cut short)
        public List<StoryboardSheet> Sheets = new List<StoryboardSheet>();

        /// <summary>The storyboard set with the largest tiles, or null when yt-dlp listed none with sheets.</summary>
        public static Storyboard FromFormats(ArrayList formats) {
            Storyboard best = null;
            foreach (var o in formats) {
                var f = o as IDictionary<string, object>;
                if (f == null || Json.Str(f, "ext") != "mhtml") continue;
                var sb = new Storyboard {
                    Columns = (int)Json.Num(f, "columns", 0), Rows = (int)Json.Num(f, "rows", 0),
                    TileWidth = (int)Json.Num(f, "width", 0), TileHeight = (int)Json.Num(f, "height", 0)
                };
                if (sb.Columns <= 0 || sb.Rows <= 0 || sb.TileWidth <= 0 || sb.TileHeight <= 0) continue;
                double at = 0;
                foreach (var fo in Json.Arr(f, "fragments")) {
                    var frag = fo as IDictionary<string, object>;
                    string url = Json.Str(frag, "url");
                    double dur = Json.Num(frag, "duration", 0);
                    if (url == null || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || dur <= 0) { sb.Sheets.Clear(); break; }
                    sb.Sheets.Add(new StoryboardSheet { Url = url, Start = at, Duration = dur });
                    at += dur;
                }
                if (sb.Sheets.Count == 0) continue;
                double fps = Json.Num(f, "fps", 0);
                sb.Interval = fps > 0 ? 1 / fps : sb.Sheets[0].Duration / (sb.Columns * sb.Rows);
                if (best == null || sb.TileWidth * sb.TileHeight > best.TileWidth * best.TileHeight) best = sb;
            }
            return best;
        }

        public StoryboardTile TileAt(double t) {
            int per = Columns * Rows;
            double n = Math.Floor(Math.Max(0, t) / Interval);
            int sheet = (int)Math.Min(Sheets.Count - 1, Math.Floor(n / per));
            int idx = (int)Math.Max(0, Math.Min(per - 1, n - (double)sheet * per));
            return new StoryboardTile { Sheet = sheet, Column = idx % Columns, Row = idx / Columns };
        }
    }
}
