# Lecture Player · مشغل المحاضرات

**A Windows desktop player for Linktivity `.lrec` recordings, built with C# and WPF.**  
Developed by [Hamza Sayha](https://github.com/Hamzasayha).

[![Download for Windows](https://img.shields.io/badge/Download_for_Windows-LecturePlayer.exe-00698C?style=for-the-badge)](https://github.com/Hamzasayha/LecturePlayer/releases/latest/download/LecturePlayer.exe)  
[Release notes](https://github.com/Hamzasayha/LecturePlayer/releases/latest) · [العربية](#الاستخدام-بالعربية)

Open a recording, browse scene thumbnails and jump to a message in the recorded chat. Playback and conversion run locally. No lecture files are included in this repository.

## Using the player

1. Download **LecturePlayer.exe** from [Releases](https://github.com/Hamzasayha/LecturePlayer/releases/latest).
2. On Windows 10 or 11, use .NET Framework 4.8 and either the 32-bit TrueSpeech decoder or a compatible [FFmpeg build](https://www.gyan.dev/ffmpeg/builds/). To use FFmpeg, place a trusted standalone `ffmpeg.exe` next to the player.
3. Drag a supported `.lrec` recording into the window. Choose **Scenes** or **Chat** to navigate, or **Export** to save an MP4 video or WAV audio file.

MP4 export requires FFmpeg with libx264 and AAC support. Chat is shown in the player and is excluded from exported video. Recordings with different codecs or layouts may not work.

## How it works

| Component | Responsibility |
| --- | --- |
| `Recording.cs` | Reads timestamped packets, reconstructs screen updates, mixes audio and retrieves recorded chat. |
| `Playback.cs` | Queues PCM audio and tracks the playback position at speeds from 0.75× to 2×. |
| `Midad.cs`, `Player.xaml` | Renders slides, builds a scene index and restores the last playback position. |
| `Features.cs`, `Theme.cs` | Manages chat navigation, Arabic and English text, and light and dark themes. |
| `Export.cs` | Writes WAV files and sends video frames to FFmpeg for MP4 export. |

## Building on Windows

Download or clone this repository. Run `Build.cmd` from the extracted project directory with .NET Framework 4.8 installed. The build targets x86 for compatibility with the 32-bit audio codec. The executable is created in the same folder.

## الاستخدام بالعربية

[تحميل مشغل المحاضرات لويندوز](https://github.com/Hamzasayha/LecturePlayer/releases/latest/download/LecturePlayer.exe)

اسحب محاضرة بصيغة ‎`.lrec` إلى النافذة. اختر مشهدًا من الفهرس أو اضغط على رسالة في المحادثة للانتقال إلى وقتها. يمكنك تغيير اللغة والمظهر، وسيحفظ التطبيق موضع التوقّف.

- لتشغيل الصوت تحتاج إلى ترميز TrueSpeech بنسخة 32 بت أو إلى FFmpeg.
- لتصدير فيديو MP4، ضع ملف `ffmpeg.exe` بجانب المشغل. يمكنك أيضًا تصدير الصوت وحده بصيغة WAV.
- استخدم المسافة للتشغيل والإيقاف، والسهمين الأيمن والأيسر للتنقل عشر ثوانٍ، وF11 لملء الشاشة.

مشروع مستقل غير تابع للجامعة.  
Independent project. No university affiliation or endorsement.

