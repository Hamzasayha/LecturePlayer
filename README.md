# Lecture Player

A Windows desktop player for Linktivity `.lrec` recordings. Review slides, listen to the lecture and jump to a question in the recorded chat, all on the same timeline.

**[Try the interactive preview](https://hamzasayha.github.io/LecturePlayer/)** · [Release notes](https://github.com/Hamzasayha/LecturePlayer/releases/latest)

## Download for Windows

**[Download LecturePlayer.exe](https://github.com/Hamzasayha/LecturePlayer/releases/latest/download/LecturePlayer.exe)** · 64.5 KB · [All release files](https://github.com/Hamzasayha/LecturePlayer/releases/latest#assets)

Use Windows 10 or 11 with .NET Framework 4.8. Open the downloaded executable to start the player. The source archives on GitHub are for developers.

- **Audio playback** requires a 32-bit TrueSpeech decoder or FFmpeg for TrueSpeech recordings.
- **MP4 export** requires FFmpeg. Place a standalone `ffmpeg.exe` with libx264 and AAC support beside `LecturePlayer.exe`.

## Review a lecture

1. Drag a local `.lrec` file onto the player or open it from the file picker.
2. Select a scene to jump to a slide. If the recording contains chat, select a message to replay the moment it was sent.
3. Adjust the speed from 0.75× to 2× or resume from your last position.
4. Export an MP4 to share slides with audio, or a WAV file for audio only.

The player supports English and Arabic, with light and dark themes. It works offline with local recordings.

## Build from source

On Windows, install .NET Framework 4.8, download the source and run `Build.cmd` from the project directory. It builds the x86 WPF application, `LecturePlayer.exe`. FFmpeg is a separate dependency.

| File | Responsibility |
| --- | --- |
| `Recording.cs` | Read the lecture recording and its timeline |
| `Playback.cs` | Handle playback and synchronization |
| `Player.xaml` and `Midad.cs` | Define the WPF window and handle user interaction |
| `Features.cs` and `Theme.cs` | Provide player tools and appearance settings |
| `Export.cs` | Export video and audio |

## Credits

Developed by [Hamza Sayha](https://github.com/Hamzasayha) as an independent project. [FFmpeg](https://ffmpeg.org/) supports audio decoding and video export. See [Windows builds and source information](https://www.gyan.dev/ffmpeg/builds/).
