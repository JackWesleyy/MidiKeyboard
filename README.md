# MidiKeyboard

一个 Windows MIDI 键盘练习/演奏工具，使用 WinForms、NAudio 和 MeltySynth 构建。

## 功能

- 支持从 C4 到 B6 的三八度电脑键盘映射
- 内置 GeneralUser GS SoftSynth 音色库，可直接发声
- 支持音色参数调整、键位映射编辑、录音、播放和节拍器
- 发布为 Windows GUI 程序，双击运行时不会弹出终端窗口

## 默认键位

```text
C4-B4: Z S X D C V G B H N J M
C5-B5: Q 2 W 3 E R 5 T 6 Y 7 U
C6-B6: I 9 O 0 P [ - ] = \ Backspace Enter
```

## 编译

```powershell
dotnet build .\MidiKeyboard\MidiKeyboard.Client\MidiKeyboard.Client.csproj --configuration Release
```

## 发布

```powershell
dotnet publish .\MidiKeyboard\MidiKeyboard.Client\MidiKeyboard.Client.csproj --configuration Release --runtime win-x64 --self-contained false
```

仓库中已经包含默认 SoundFont 音色库，clone 后可以直接编译运行并发声。
