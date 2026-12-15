# Lecture Player

Play Linktivity `.lrec` recordings offline on Windows. Select a slide or a recorded chat message to jump to that moment in the lecture.

**[Interactive preview](https://hamzasayha.github.io/LecturePlayer/)** · [Release notes and all files](https://github.com/Hamzasayha/LecturePlayer/releases/latest)

## Download for Windows

**If you are unsure, choose Portable for 64-bit Windows.** Both editions run the same player. Portable includes FFmpeg, which handles lecture audio and MP4 export. You only need one download.

| | [Download Portable](https://github.com/Hamzasayha/LecturePlayer/releases/latest/download/LecturePlayer-Portable.rar) | [Download Lightweight](https://github.com/Hamzasayha/LecturePlayer/releases/latest/download/LecturePlayer.exe) |
| --- | --- | --- |
| Best for | Most users on 64-bit Windows | Users who already have FFmpeg or a compatible audio decoder |
| Download | 64.99 MB · RAR archive | 64.5 KB · EXE file |
| First step | Extract with 7-Zip or WinRAR and open `LecturePlayer-Portable.exe` | Open `LecturePlayer.exe` directly |
| TrueSpeech audio | Ready to use | Requires FFmpeg or a 32-bit TrueSpeech decoder |
| MP4 export | Ready to use | Requires FFmpeg even if audio already works |

Both editions require Windows 10 or 11 with .NET Framework 4.8. The source code archives on GitHub are for developers.

### Setup

- **Portable** saves the player, FFmpeg and license notices under `%LOCALAPPDATA%\LecturePlayerPortable` on first launch.
- **Lightweight** can use a separate copy of FFmpeg. Place a standalone `ffmpeg.exe` with libx264 and AAC support in the same folder as `LecturePlayer.exe` to enable both audio playback and MP4 export.

## Review a lecture

1. Drag a local `.lrec` file onto the player or open it from the file picker.
2. Select a scene to jump to a slide. If the recording contains chat, select a message to replay the moment it was sent.
3. Adjust the speed from 0.75× to 2× or resume from your last position.
4. Export an MP4 to share slides with audio, or a WAV file for audio only.

The player supports English and Arabic, with light and dark themes. It works offline with local recordings.

## Build from source

On Windows, install .NET Framework 4.8, download the source and run `Build.cmd` from the project directory. It builds the x86 WPF application, `LecturePlayer.exe`. The portable launcher and FFmpeg are packaged separately.

| File | Responsibility |
| --- | --- |
| `Recording.cs` | Read the lecture recording and its timeline |
| `Playback.cs` | Handle playback and synchronization |
| `Player.xaml` and `Midad.cs` | Define the WPF window and handle user interaction |
| `Features.cs` and `Theme.cs` | Provide player tools and appearance settings |
| `Export.cs` | Export video and audio |

## Credits

Developed by [Hamza Sayha](https://github.com/Hamzasayha) as an independent project. The portable edition uses [FFmpeg](https://ffmpeg.org/). See the included notices and [Windows builds and source information](https://www.gyan.dev/ffmpeg/builds/).
