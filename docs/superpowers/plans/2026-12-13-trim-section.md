# Section download Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Optional trim panel in JupJup: pick start/end on a timeline, preview the part with sound, save only that part.

**Architecture:** Pure logic (time text, range clamping, storyboard tile lookup, preview-format pick, yt-dlp args, names) in `src/`, covered by `tests/`. WPF pieces (range bar, trim panel, MediaElement) in `ui/`. The default screen is untouched unless the trim button is pressed.

**Tech Stack:** C# 5 / .NET Framework 4.8 / WPF, csc.exe via build.ps1; yt-dlp + FFmpeg.

**Spec:** `docs/superpowers/specs/2026-12-13-trim-section-design.md`

## Global Constraints
- No NuGet, no new tools; only yt-dlp / FFmpeg / Deno already installed by the app.
- Every user-facing word in `src/Strings.cs` via `T(ko, en)`; no Hangul literals elsewhere in `src/`.
- C# 5 syntax only (csc.exe from .NET Framework 4: no `$""`, no `?.`, no expression-bodied members).
- Default window: same size and layout as 1.0.1 when the trim button is not pressed.
- Cutting: `--download-sections "*S-E"` without `--force-keyframes-at-cuts`.
- Minimum section 1 s. Saved name tag `[1m05s-2m30s]`.

## Review Focus
- Typed times out of range (end past the video, start after end) → clamped, never an error or a 0-length section.
- Section equal to the whole video → downloads as a normal full save (no tag, no sections arg).
- Link changed or new link while the panel is open → panel closes, range resets.
- No muxed preview stream (common today) → falls back to a ≤360p clip download; failure only shows a message.
- Unknown duration (live) → no trim button.

---

### Task 1: Time text
**Files:** Create `src/TimeText.cs`; Test `tests/TimeTextTests.cs`
**Produces:** `static bool TimeText.TryParse(string text, out double seconds)`, `static string TimeText.Format(double seconds)`, `static string TimeText.FileTag(double start, double end)`, `static string TimeText.SectionArg(double start, double end)`
- [ ] Tests: `TryParse("75")`→75, `"1:15"`→75, `"1:02:03"`→3723, `"1:15.5"`→75.5, `" 0:05 "`→5; rejects `""`, `"a"`, `"1:75"`, `"-3"`, `"1:2:3:4"`. `Format(75)`="1:15", `Format(3723)`="1:02:03", `Format(5.9)`="0:05" (floor). `FileTag(65,150)`="1m05s-2m30s", `FileTag(3723,3800)`="1h02m03s-1h03m20s". `SectionArg(65.25,150)`="*65.25-150" (invariant culture).
- [ ] Run `test.ps1 TimeText` → FAIL; implement; → PASS; commit.

### Task 2: Section range clamping
**Files:** Modify `src/Model.cs` (add `SectionRange { double Start, End; }`, `SaveRequest.Section` field, `LinkInfo.PreviewUrl`, `LinkInfo.Storyboard`); Create `src/Section.cs`; Test `tests/SectionTests.cs`
**Produces:** `static SectionRange Section.Clamp(double start, double end, double duration, bool keepStart)`, `static bool Section.IsWhole(SectionRange r, double duration)`, `const double Section.MinLength = 1`
- [ ] Tests: Clamp(-5,500,300,true)→(0,300); Clamp(100,50,300,true)→(100,101); Clamp(100,50,300,false)→(49,50); Clamp(299.8,300,300,true)→(299,300); IsWhole((0,300),300) true, IsWhole((0,299.5),300) false (tolerance 0.25 s).
- [ ] Fail → implement → pass → commit.

### Task 3: Storyboard + preview stream from lookup JSON
**Files:** Create `src/Storyboard.cs`; Modify `src/Probe.cs` (fill `PreviewUrl`, `Storyboard` in `FromYtDlpJson`); Test `tests/StoryboardTests.cs`
**Produces:** class `Storyboard { int Columns, Rows, TileWidth, TileHeight; List<StoryboardSheet> Sheets; }`, `StoryboardSheet { string Url; double Start, Duration; }`, `static Storyboard Storyboard.FromFormats(ArrayList formats)` (largest `sb*`/mhtml format with rows, columns, fragments), `StoryboardTile Storyboard.TileAt(double t)` → `{ int Sheet, Column, Row }`, `static string Probe.PreviewStreamUrl(ArrayList formats)` (muxed avc1+mp4a, https, height ≤ 480, closest to 360; null if none).
- [ ] Tests (inline JSON): 3x3 sheets of 18 s each → TileAt(0)=(0,0,0), TileAt(19)=(1,0,0) wait (19-18)/2=0 → (1,0,0); TileAt(23)=(1,2,0); TileAt(35.9)=(1,2,2); past end → last sheet clamped tile. Picks sb0 over sb1. No storyboard → null. PreviewStreamUrl picks the 360p muxed format over 240p, ignores video-only avc1 and m3u8; mv.json fixture → null.
- [ ] Fail → implement → pass → commit.

### Task 4: Section download args and names
**Files:** Modify `src/Downloader.cs`, `src/Naming.cs`; Test `tests/SectionDownloadTests.cs`
**Consumes:** Task 1 `SectionArg`, `FileTag`; Task 2 `SaveRequest.Section`, `Section.IsWhole`.
**Produces:** `Naming.VideoName(..., string tag)` / `AudioName(..., string tag)` overloads (tag null = old name); `Downloader.PreviewArgs(LinkInfo info, SectionRange r, string ffmpeg, string deno)`; `static SectionRange Downloader.EffectiveSection(SaveRequest r)` (null when no section or whole).
- [ ] Tests: video & audio args with section contain `--download-sections` `*65-150` and no `--force-keyframes-at-cuts`; output template contains `[1m05s-2m30s]`; whole-video section → args identical to no section. `VideoName("t","id",1920,1080,"AV1","mp4","1m05s-2m30s")`="t [id] [1m05s-2m30s] [1920x1080 AV1].mp4". PreviewArgs: `-f` = `b[vcodec^=avc1][acodec^=mp4a][height<=480]/bv*[vcodec^=avc1][height<=480]+ba[acodec^=mp4a]/w`, merge `mp4`, contains section arg, `-o` = `preview.%(ext)s`.
- [ ] Publish uses the tag when the request has an effective section.
- [ ] Fail → implement → pass → commit.

### Task 5: Preview clip download
**Files:** Create `src/Preview.cs`
**Consumes:** Task 4 `PreviewArgs`.
**Produces:** `static string Preview.Dir`, `static string Preview.FetchClip(LinkInfo info, SectionRange r, CancellationToken ct)` (runs yt-dlp into a fresh subfolder of `%LOCALAPPDATA%\JupJup\preview`, returns the mp4 path or throws InvalidOperationException with a Strings message), `static void Preview.Cleanup()`.
- [ ] Offline test: `Preview.Dir` under LocalApplicationData\JupJup\preview; Cleanup on missing dir does nothing.
- [ ] Commit.

### Task 6: Trim panel UI
**Files:** Create `ui/RangeBar.cs`; Modify `ui/MainWindow.xaml`, `ui/MainWindow.cs`, `src/Strings.cs`, `src/Program.cs` (screenshot state 8).
**Consumes:** Tasks 1–5.
- [ ] RangeBar: FrameworkElement drawn in code (track, selected band, two handles, playhead); properties `Duration`, `Start`, `End`, `Playhead`; events `RangeChanging(bool startHandle)`, `RangeChanged`, `Seek(double t)`; keyboard: Left/Right moves the focused handle 1 s.
- [ ] XAML: `TrimBtn` (Plain style, docked right in ChoiceRow) and collapsed `TrimPanel` under ChoiceRow: 16:9 preview `Grid` (Image + MediaElement + play button overlay), RangeBar, row with start box, end box, length text.
- [ ] MainWindow: toggle panel; reset on new link; hide button when `DurationSec <= 0`; typed times commit on Enter/LostFocus via `TimeText.TryParse` + `Section.Clamp`; drag shows storyboard tile (CroppedBitmap of cached sheet); Play: PreviewUrl in MediaElement from Start, stop at End; on MediaFailed or no URL → `Preview.FetchClip` then play local file; Save passes `Section` when panel open; `Preview.Cleanup()` on close; Done message mentions the range.
- [ ] Strings (ko/en): Trim, TrimClose, PlayPart, Pause, Start, End, Length(x), PreparingPreview, PreviewFailed(detail), SavedPart(range).
- [ ] Linux test run (logic) passes; Windows build/screenshot by the owner.
- [ ] Commit.

### Task 7: README
- [ ] README.ko.md / README.md: one short section on 구간 편집 and its keyframe note. Commit.
