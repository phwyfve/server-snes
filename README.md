# Emulation Streaming Server

## Description

This repository contains a Unity-based SNES game streaming system with the following components:

- **Unity headless game server**: Runs and streams an SNES emulator (`Assets/EmuServer` folder)
- **Unity client application**: Connects to the game server, receives the stream, and sends user inputs
- **Nakama backend**: Handles authentication and matchmaking
- **WebApp client**: Web interface to connect to the server and play games (separate repository)

### Unity Dependencies

| Library | Description | Link |
|---------|-------------|------|
| **RetroUnity** | SNES emulator wrapper for Unity using libretro | [GitHub](https://github.com/Scorr/RetroUnity) |
| **Nakama** | Session data sharing (player inputs and signaling) | [GitHub](https://github.com/heroiclabs/nakama) |
| **WebRTC** | Video and audio streaming | [GitHub](https://github.com/microsoft/MixedReality-WebRTC) |
| **Zenject** | Dependency injection for Unity3D | [GitHub](https://github.com/modesttree/Zenject) |


## Installation

Everything runs on one Linux machine (Ubuntu 22.04 or later). `docs/RESURRECTION.md`
describes the state of each component and what is left to do.

In the examples `example.org` is the public host name of the machine and
`/home/admin/_emu` the installation folder.

### 1. Prerequisites

```bash
sudo apt install docker.io docker-compose-v2 nodejs npm certbot libx11-6
```

```bash
sudo certbot certonly --standalone -d example.org
```

### 2. Native WebRTC plugin

`Assets/EmuServer/Plugins/LinuxX64/libwebrtc_unity_plugin.so` is committed. To
rebuild it after a change in `unityplugin/` (no Chromium checkout needed):

```bash
sudo apt install libx11-dev
```

```bash
./unityplugin/build-linux.sh
```

### 3. Unity headless game server

Open the project with Unity 2020.3 LTS (Linux build support installed) and use
`Build Tool > Build Linux Server`, or from a shell:

```bash
Unity -batchmode -quit -projectPath . -buildTarget StandaloneLinux64 -executeMethod Emu.Editor.BatchBuild.BuildLinuxServer -logFile -
```

Copy the content of `Builds/EmuServerLinux` to `/home/admin/_emu/worker`, then in
`/home/admin/_emu/worker/EmuServer_x64_Data/StreamingAssets`:

- edit `emuConfig.json`: `serverKey` is the `NAKAMA_SERVER_KEY` of step 4,
  `serverDeviceId` is the Nakama login of the game server, a private value
  that must start with `4server4` (for example `4server4-` followed by the
  output of `openssl rand -hex 16`);
- add your game files. ROMs are not part of this repository: provide your own,
  legally obtained. The file names expected for each game of the web app are
  listed in `data-sync/modules/match-emulation.go` (`romFileName`).

### 4. Nakama, PostgreSQL and nginx

```bash
cd data-sync
cp .env.example .env
```

Fill in `.env` (host name, web app folder, secrets), then:

```bash
sudo docker compose up -d --build
```

nginx listens on `HTTPS_PORT` (9443 by default): it serves the web app under
`/arcaderoom/` and proxies the Nakama API and websocket. Nakama itself is only
bound to localhost. Open `HTTPS_PORT`/tcp and the UDP ports used by WebRTC in
the firewall, and keep port 5000 (launcher) closed.

Never commit `.env` or a filled `emuConfig.json`.

### 5. Launcher

The launcher starts one game server per match, on request of the Nakama module.

```bash
cd launcher-worker
npm install
LAUNCHER_TOKEN=<EMU_LAUNCHER_TOKEN of data-sync/.env> ./run.sh
```

`EMU_WORKER_BIN` overrides the path of the game server
(`/home/admin/_emu/worker/EmuServer_x64` by default).

### 6. WebApp

Build the `arcade-room-js` repository (see its `.env.example`) and copy its
`dist` folder to the `WEBAPP_DIST` folder of `data-sync/.env`.

### 7. STUN (optional)

`emuConfig.json` and the web app use a public STUN server by default.
`_stun/run.sh` starts your own.

---

## Streaming Format Details

### WebRTC Streaming Pipeline Architecture

The streaming uses the WebRTC library (Google Chromium C++) integrated into a C#/Unity application.

#### 1. Native DLL Creation

- Compile Chromium: [Official Documentation](https://webrtc.github.io/webrtc-org/native-code/development/)
- Create a target in the Ninja build file to compile files in the `unityplugin` folder
- Copy the DLL to the Unity application's `Plugins` folder

#### 2. Send Frames Pipeline

**File:** [`Assets/EmuServer/Scripts/Core/LibRetroVideoSource.cs`](Assets/EmuServer/Scripts/Core/LibRetroVideoSource.cs)

- The `CaptureFrame` function is scheduled to run at 30 FPS
- On first call, a byte array is created and pinned in memory using the C# API, ensuring its reference remains constant during runtime
- Every time a frame is available, data is copied from the libretro Unity texture to the pinned array

**File:** [`Assets/EmuServer/Scripts/Workflow/ServerGameWorkflow.cs`](Assets/EmuServer/Scripts/Workflow/ServerGameWorkflow.cs)

- Data is converted from ARGB 16-bit to YUV I420 (native WebRTC format)
- The pointer to the YUV array is sent to the C++ WebRTC API and transmitted over the network

#### Audio Pipeline

**Files:** [`Assets/EmuServer/Scripts/Core/IEmuAudioSource.cs`](Assets/EmuServer/Scripts/Core/IEmuAudioSource.cs), [`unityplugin/custom_audio_device_manager.cc`](unityplugin/custom_audio_device_manager.cc)

- The libretro core produces one batch of stereo 16-bit samples per emulated video frame, at its own sample rate (32040 Hz for snes9x)
- Each batch is pushed as is to the plugin (`PushAudioSample`), which stores it in a FIFO
- The custom audio device module of the plugin reads the FIFO every 10 ms, resamples it to 48 kHz stereo and delivers it to WebRTC as if it came from a microphone. The resampling ratio follows the fill level of the FIFO, so the emulator clock and the audio clock cannot drift apart
- The voice processing of WebRTC (echo cancellation, noise suppression, gain control) is disabled for this track
- The web app asks for stereo Opus at 128 kbit/s in its SDP offer

#### 3. Receive Frames Pipeline

**From the WebApp:**
- Received frames are automatically displayed on a video canvas

**From the Unity App:**
- Frames must be converted from YUV to ARGB
- Then applied to the Unity texture
- The receive pipeline can also be handled in a shader (for the texture application part)


## Game Server Application initialisation (using Dependency Injection)
Server app components definition : Assets\EmuServer\Scripts\Core\EmuServerInstaller.cs 
Root Game Workflow ServerGameWorkflow.cs (implementation of the game flow, establish the streaming connection with players, push game video frames to players )


## Unity client Dependency Injection (using Dependency Injection)
App components definition : Assets\Emur\Scripts\Core\AppInstaller.cs
Application services, and view workflows (Menu, Load Game Wait Screen, Game Display) 