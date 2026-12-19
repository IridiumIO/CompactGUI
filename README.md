<p align="center"><img src="https://github.com/IridiumIO/CompactGUI/assets/1491536/64f66b5d-0710-4f66-8b88-6a69f7eb9b63" width="500"></p>

<p align="center">
  <a href="https://github.com/IridiumIO/CompactGUI/releases">
    <img alt="GitHub Downloads (all assets, all releases)" src="https://img.shields.io/github/downloads/IridiumIO/CompactGUI/total?style=for-the-badge&logo=github"></a>&nbsp;&nbsp;&nbsp;&nbsp;
  
  <a href="https://github.com/IridiumIO/CompactGUI/releases">
    <img alt="GitHub Release" src="https://img.shields.io/github/v/release/IridiumIO/CompactGUI?style=for-the-badge"></a>
  </br> 
</p>


<p align="center"><b>CompactGUI transparently compresses your games and programs reducing the space they use without affecting their functionality. It works directly with the Win32 API to achieve the same thing as the native <code>compact.exe</code> command-line tool available from Windows 10 onwards.</b></p>

&nbsp;
&nbsp;

<p align="center"><img src="CompactGUI/assets/Home.png" width="750"/></p>
<p align="center">
<img src="CompactGUI/assets/Compression.png" width="250"/>
<img src="CompactGUI/assets/Database.png" width="250"/>
<img src="CompactGUI/assets/Watcher.png" width="250"/>
</p>

---


<p align="center">
  <a href="README/"><img src="https://img.shields.io/badge/Readme%20Translations-606070?style=for-the-badge&logo=data:image/svg%2bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIGhlaWdodD0iNDhweCIgdmlld0JveD0iMCAtOTYwIDk2MCA5NjAiIHdpZHRoPSI0OHB4IiBmaWxsPSIjYTFlMWZmIj48cGF0aCBkPSJNMzIzLTExMS41UTI1MC0xNDMgMTk2LTE5N3QtODUtMTI3LjVRODAtMzk4IDgwLTQ4MnQzMS0xNTYuNVExNDItNzExIDE5Ni03NjV0MTI3LTg0LjVRMzk2LTg4MCA0ODAtODgwdDE1NyAzMC41UTcxMC04MTkgNzY0LTc2NXQ4NSAxMjYuNVE4ODAtNTY2IDg4MC00ODJ0LTMxIDE1Ny41UTgxOC0yNTEgNzY0LTE5N3QtMTI3IDg1LjVRNTY0LTgwIDQ4MC04MHQtMTU3LTMxLjVaTTQ4MC0xMzhxMzUtMzYgNTguNS04Mi41VDU3Ny0zMzFIMzg0cTE0IDYwIDM3LjUgMTA4dDU4LjUgODVabS04NS0xMnEtMjUtMzgtNDMtODJ0LTMwLTk5SDE3MnEzOCA3MSA4OCAxMTEuNVQzOTUtMTUwWm0xNzEtMXE3Mi0yMyAxMjkuNS02OVQ3ODgtMzMxSDYzOXEtMTMgNTQtMzAuNSA5OFQ1NjYtMTUxWk0xNTItMzkxaDE1OXEtMy0yNy0zLjUtNDguNVQzMDctNDgycTAtMjUgMS00NC41dDQtNDMuNUgxNTJxLTcgMjQtOS41IDQzdC0yLjUgNDVxMCAyNiAyLjUgNDYuNVQxNTItMzkxWm0yMjEgMGgyMTVxNC0zMSA1LTUwLjV0MS00MC41cTAtMjAtMS0zOC41dC01LTQ5LjVIMzczcS00IDMxLTUgNDkuNXQtMSAzOC41cTAgMjEgMSA0MC41dDUgNTAuNVptMjc1IDBoMTYwcTctMjQgOS41LTQ0LjVUODIwLTQ4MnEwLTI2LTIuNS00NXQtOS41LTQzSDY0OXEzIDM1IDQgNTMuNXQxIDM0LjVxMCAyMi0xLjUgNDEuNVQ2NDgtMzkxWm0tMTAtMjM5aDE1MHEtMzMtNjktOTAuNS0xMTVUNTY1LTgxMHEyNSAzNyA0Mi41IDgwVDYzOC02MzBabS0yNTQgMGgxOTRxLTExLTUzLTM3LTEwMi41VDQ4MC04MjBxLTMyIDI3LTU0IDcxdC00MiAxMTlabS0yMTIgMGgxNTFxMTEtNTQgMjgtOTYuNXQ0My04Mi41cS03NSAxOS0xMzEgNjR0LTkxIDExNVoiLz48L3N2Zz4="/></a>
</p>


&nbsp;

**How it works**:

CompactGUI is a friendly interface that makes use of the underlying filesystem compression algorithms exposed by the Windows Overlay Filter (WOF) Driver, utilising high-performance compression that was first introduced in Windows 10. It allows compression of any files or folders (with a focus on games) to occur transparently, without any resultant performance loss and allowing large disk storage savings.

**Transparently? What does that mean?**

Transparent compression means that files can still be used normally on the computer as if nothing had happened - they don't get repackaged like Zip and Rar files do. You can still browse, launch games and programs exactly as you did before, except they take up less space.

**How is this different from the built-in compression in older versions of Windows?**

This is _similar_ to the old compression built-in to Windows (Right click > Properties > Compress to save space) however the newer algorithms introduced in Windows 10+ are far superior, resulting in greater compression ratios with almost no performance impact. [More information can be found here](<https://msdn.microsoft.com/en-us/library/windows/desktop/hh920921(v=vs.85).aspx>)

<h2>Installation  </h> 
   
####

<img alt="Static Badge" src="https://img.shields.io/badge/DOWNLOAD%20From%20Github-steelblue?style=for-the-badge&logo=github&link=https%3A%2F%2Fgithub.com%2FIridiumIO%2FCompactGUI%2Freleases">

Or install with Winget:

```py
winget install CompactGUI
```

## Uses

Use this tool to compress folders while still being able to use/run them normally:

- Reduce the size of games (e.g. ARK-Survival Evolved: 169 GB > 91.2 GB)
- Reduce the size of programs (e.g. Adobe Photoshop: 1.71 GB > 886 MB)
- Compress any other folder on your computer

## Extra Features

- Visual feedback on compression progress and statistics
- Configurable list of poorly-compressed filetypes that can be skipped, editable per-folder
- Compression Estimation - built using over 100,000 community submission (honestly it was way more, but I didn't realise google forms broke at 100,000 so I've lost a lot of submissions) for accurate data on many Steam Games
  - Non-Steam games can still utilise an algorithmic estimation instead that still gives a reasonable idea of compressability.
  - If you would like to contribute, Steam game results can be submitted to the online database from within CompactGUI
- Integration into Windows Explorer context menus for easier use.
- Analyze the status of existing folders
- Incremental compression - repeat runs check the folder for changes. Windows tracks compressed files. CompactGUI remembers files that saved no space for the selected algorithm in `CompressionHistory` under its local data folder. Updated files are retried, even when a patch preserves the file size and last-write date. Deleting the history is safe and makes CompactGUI try those files again.
- Background Watcher - keeps track of folders and monitors them for changes (e.g. Steam game updates) and automatically keeps them compressed in the background.

<h4 align="center"><b>See the <a href="https://github.com/ImminentFate/CompactGUI/wiki/Community-Compression-Results">Wiki</a> for a list of <a href="https://github.com/ImminentFate/CompactGUI/wiki/Community-Compression-Results"><img src="https://img.shields.io/badge/12809-Games-blue.svg"></a> that have been tested from over 100,000 submissions </b></h3>
<p>&nbsp;</p>

## Caveat

**This tool should not be used on games that utilise DirectStorage on Windows 11.**

DirectStorage is a new API that allows games to load assets directly from the SSD, bypassing the CPU. Compressed files will need to be decompressed before being sent to the GPU, which will negate any performance gains.

## Background

Windows 10 introduced a little-known but very useful tool called `compact.exe` that allows one to compress folders and files on disk, decompressing them at runtime. With any modern CPU (I have tested as old as an i3-370M from 2010 with negligible impact), this added load is hardly noticed, and the space savings are of most use on those with smaller SSDs.

As program folders and games can be shrunk by up to 60%, this has the added bonus of potentially reducing load times - especially on slower HDDs.

More information on the inbuilt Windows function can be found [here](https://technet.microsoft.com/library/bb490884.aspx) and [here](<https://msdn.microsoft.com/library/windows/desktop/hh920921(v=vs.85).aspx>) or by typing `compact /q` into the commandline

This tool is intentionally designed to only compress folders and files. Whole drives and entire Windows installations cannot be modified from within CompactGUI - users seeking that functionality should use `compact /compactOS` from the commandline.

The compression is fully transparent - programs, games and files can still be accessed as normal, and show up in Explorer as they normally would — they'll just be decompressed into RAM at runtime, staying compressed on disk.

## Compression Modes

By default, the program runs Compact with the `XPRESS8K` algorithm active. This provides a good balance between compression speed and size reduction. The default that Windows uses is `XPRESS4K` which is faster but compresses less.

Optional Compression Modes:

| Algorithm | Core Advantages                  | Detailed Description                                                                                                |
| :-------- | :------------------------------- | :------------------------------------------------------------------------------------------------------------------ |
| XPRESS4K  | Fastest, but weakest             | Suitable for game files with extremely high read speed requirements, it can maximize performance while compressing. |
| XPRESS8K  | Balance of speed and compression | A better balance has been achieved between compression speed and compression ratio.                                 |
| XPRESS16K | Slower, but stronger             | Suitable for scenarios with limited storage space and low loading speed requirements.                               |
| LZX       | Slowest, but strongest           | Suitable for storing archived files, backup data, or cold data that is not frequently accessed.                     |

---

### Like this project?

Please consider leaving a tip on Ko-Fi :)

 <p align="center"><a href='https://ko-fi.com/iridiumio' target='_blank'><img height='42' style='border:0px;height:42px;' src='https://cdn.ko-fi.com/cdn/kofi3.png?v=3' border='0' alt='Buy Me a Coffee at ko-fi.com' /></a></p>

