# Youtube下载器

Windows 10/11 x64 视频下载器。粘贴链接后可查看封面、标题和可用画质，选择画质后下载，自动合并画面和声音。

## 下载和使用

1. 打开 [Releases](https://github.com/meguru296/Youtube-Downloader/releases/latest)，下载 Windows x64 便携包并完整解压。
2. 双击 **视频下载器.exe**。
3. 粘贴视频链接，点击 **解析视频**。
4. 选择画质和保存位置，再点击 **开始下载**。

需要 Windows 10/11 x64 与 .NET Framework 4.8。便携包内含 yt-dlp、FFmpeg 和 Node.js。使用说明和第三方许可随包提供。

## 构建

在 Windows PowerShell 中运行 `.\build.ps1`。生成的界面程序位于 `dist`。运行自建版本时，将相应的 Windows x64 组件 `yt-dlp.exe`、`ffmpeg.exe`、`node.exe` 放入 `dist/bin`。可直接从便携包取用这些组件。
