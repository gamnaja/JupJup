# Section download ("구간 편집") — design

## Why
The owner wants to save only part of a YouTube video (as video or audio) and to check, before saving,
that the chosen part is the right one. Today JupJup always saves the whole video.

## Goals
- After a link is found, an optional **구간 편집 / Trim** button. Pressing it opens a trim panel inside the
  same window; pressing it again closes the panel and the next download is the whole video again.
- Trim panel: a preview box where the thumbnail is, a timeline with a start handle and an end handle,
  start/end time boxes that can be typed into, and a play button that plays only the chosen part.
- Dragging a handle shows the frame at that time in the preview box (YouTube storyboard images).
- Playback is low quality (360p is enough) with sound.
- Download saves only the chosen part, in the mode and quality/format already chosen.

## Non-goals
- No frame-accurate cutting or re-encoding (see Approaches).
- No multiple sections, no editing beyond start/end.
- No changes to the default screen when the trim button is not used.

## Anti-goals
- The default window must keep its size and layout. The panel opens, and the window grows, only after the
  button is pressed.
- A failed preview must never block the download itself.

## Constraints
- C# / .NET Framework 4.8 / WPF, built with Windows' own csc.exe (build.ps1); no NuGet.
- Tools are the existing yt-dlp, FFmpeg and Deno.
- WPF MediaElement (Media Foundation) plays H.264/AAC MP4 without extra codecs; VP9/AV1 need extensions.
- All user-facing text lives in Strings.cs in Korean and English.

## Approaches
1. **Stream preview + fallback (picked).** yt-dlp's lookup JSON already lists a muxed low-quality H.264+AAC
   stream (format 18, 360p) and the storyboard image sets. Play the stream URL in MediaElement. If there is
   no such stream or MediaElement fails, download only the chosen part at ≤360p H.264 to a temp folder and
   play that. Trade-off: the stream may be missing/blocked and its URL expires after some hours; the
   fallback costs a few seconds of waiting.
2. Always download a low-quality copy of the whole video first. Reliable, but slow for long videos.
3. Storyboard frames only, no real playback. Cheap, but no sound, so the owner can't confirm the part by ear.

Picked 1 because the owner asked for playback with sound and said 360p is enough.

## Decided with the owner
- Trim is an option; default screen nearly unchanged.
- Preview at 360p with sound.

## Builder's calls
- Cutting uses yt-dlp `--download-sections "*START-END"` without `--force-keyframes-at-cuts`: fast and keeps
  the original codec, but the start can land a few seconds early (on the previous keyframe). Re-encoding
  4K VP9/AV1 would be very slow.
- Saved names get a range tag: `Title [id] [1m05s-2m30s] [1920x1080 AV1].mp4`.
- Time boxes accept `ss`, `m:ss`, `h:mm:ss` (decimals allowed); shown as `m:ss` or `h:mm:ss`.
- Minimum section length 1 second. Trim button hidden when the duration is unknown (live streams).
- Preview temp files live in `%LOCALAPPDATA%\JupJup\preview` and are removed when the window closes.
- Panel width stays the window's 380 DIP content width; preview box 16:9.

### Added after code review

- Dragging snaps handles to whole seconds (the very end of the video stays the end), so the time boxes, the file name tag and the cut agree. Typed times may keep decimals.
- "Play part" plays the whole part up to 40 s; a longer part plays its first 15 s, then its last 15 s, so both ends can be checked. The fallback download fetches only those pieces.
- The fallback clip prefers H.264 at 360p or less, then 480p.
- Storyboard tiles use one interval for every sheet (the format's fps when given) and are cut at the reported tile size, because YouTube's last sheet is shorter.
