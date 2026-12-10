# JupJup — 유튜브 다운로더

[English](README.md)

JupJup은 유튜브 영상이나 소리를 원하는 폴더에 저장해 주는 작은 윈도우 앱이에요.
링크를 붙여넣고, 화질을 고르고, **다운로드**를 누르면 끝이에요.

![JupJup](docs/screenshot-ko.png)

- **영상**: 유튜브가 주는 화질 중에서 골라요(4K/8K, 60fps, HDR까지). 어디서나 재생되는 "호환용" H.264도 있어요.
- **소리**: MP3, WAV, 또는 변환 없는 원본 그대로.
- **포터블**: `JupJup.exe` 하나로 실행돼요. 설치도, 관리자 권한도 필요 없어요.
- **한국어 / 영어**: 윈도우 언어를 따르고, ⚙에서 바꿀 수 있어요.

## 받기

1. [Releases](../../releases)에서 `JupJup-1.0.0-win-x64.zip`을 받아요.
2. (선택) 파일 확인: PowerShell에서 `Get-FileHash .\JupJup-1.0.0-win-x64.zip`을 실행하고, 같은 릴리스의 `SHA256SUMS.txt`와 비교해요.
3. 원하는 곳에 압축을 풀어요. 예: `문서\JupJup`

윈도우 10/11 64비트와 .NET Framework 4.8이 필요해요. 윈도우에 이미 들어 있어요.

## 처음 실행

1. `JupJup.exe`를 더블클릭해요.
   코드 서명이 없어서 "Windows의 PC 보호" 창이 뜰 수 있어요. **추가 정보 → 실행**을 눌러 주세요.
2. 먼저 저장 폴더를 고르라고 나와요. **폴더 고르기**를 눌러 저장할 곳을 정해요. 파일은 그 폴더에 바로 저장돼요.
3. 도구가 없다고 나오면 **도구 설치**를 눌러요. 윈도우 기본 `winget`으로 [yt-dlp](https://github.com/yt-dlp/yt-dlp), [FFmpeg](https://ffmpeg.org), [Deno](https://deno.com)를 뒤에서 조용히 설치하고, 진행 상황은 앱에 보여 줘요. (`winget`은 윈도우 10/11에 '앱 설치 관리자'로 들어 있어요. 없으면 Microsoft Store에서 '앱 설치 관리자'를 받아 주세요.)

## 사용법

1. 유튜브 링크를 복사해요(`youtube.com`, `youtu.be`, 쇼츠, 유튜브 뮤직).
2. JupJup에서 **붙여넣기**를 누르거나 링크 칸에서 Ctrl+V를 눌러요.
3. **영상** 또는 **소리**를 고르고, 화질이나 형식을 골라요.
4. **다운로드**를 눌러요. 끝나면 **파일 위치 열기**로 폴더를 열 수 있어요.

저장 폴더를 바꾸려면 아래쪽 **📁 저장 위치**를 눌러요.
받는 도중에 **취소**를 누르면 멈추고, 다시 **다운로드**를 누르면 이어서 받아요.

### 언어 바꾸기

위쪽 ⚙을 눌러 자동(윈도우 언어), 한국어, English 중에 골라요.

### 받을 수 없는 영상

비공개·연령 제한·멤버십 영상은 유튜브 로그인이 필요한데, JupJup은 로그인하지 않아서 받을 수 없어요.
유튜브가 다운로드 도구를 잠시 막을 때도 있어요. 보통 영상이 안 받아지면 잠시 뒤에 다시 해 주세요.

## 지우기

`JupJup.exe`가 있는 폴더를 지우면 돼요. 설정은 `%APPDATA%\JupJup`에, 끝나지 않은 다운로드는 `%LOCALAPPDATA%\JupJup`에 있으니 이 두 폴더도 지워 주세요. (yt-dlp는 `%USERPROFILE%\.cache\yt-dlp`에 작은 캐시를 남겨요.)
`winget`으로 설치한 도구는 남아요. 필요 없으면 `winget uninstall yt-dlp.yt-dlp Gyan.FFmpeg DenoLand.Deno`로 지울 수 있어요.

## 직접 빌드

Visual Studio가 없어도 돼요. 윈도우에 .NET Framework용 C# 컴파일러가 들어 있어요.

```powershell
.\build.ps1        # out\JupJup.exe
.\test.ps1         # 오프라인 테스트
.\test.ps1 -Online # 크리에이티브 커먼즈 테스트 영상도 받아 봐요
.\package.ps1      # out\에 릴리스 zip과 SHA256SUMS.txt
```

## 책임 있게 받아 주세요

내가 올린 영상이나 허용하는 라이선스의 영상처럼 저장할 권리가 있는 영상만 받아 주세요. 유튜브 서비스 약관과 사는 곳의 저작권법을 지켜 주세요.

## 라이선스

[MIT](LICENSE) © 2026 gamnaja. yt-dlp, FFmpeg, Deno는 각자의 라이선스를 따르는 별도 프로젝트이고, JupJup에 들어 있지 않아요.
