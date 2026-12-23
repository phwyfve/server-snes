# Resurrection study

State of the project in December 2026, what was changed to bring it back, and
what is left to do on the target machine. The installation steps are in the
README.

## How the pieces fit

```
browser (arcade-room-js, Vue 2)
   |  HTTPS + websocket                          WebRTC (video + audio, UDP)
   v                                                        ^
nginx :9443 ── /arcaderoom/ static files                    |
   └────────── /  ──> Nakama :7350 (docker) <── websocket ──┤
                        |  Go module: match-emulation       |
                        |  POST /game (token)               |
                        v                                   |
                 launcher-worker :5000 (node, host)         |
                        |  spawn                            |
                        v                                   |
                 EmuServer_x64 (Unity headless) ────────────┘
                   snes9x_libretro.so + libwebrtc_unity_plugin.so
```

1. The player picks a game. The web app calls the `match_get` RPC; the Go
   module creates an authoritative match whose label is the game name.
2. `MatchInit` asks the launcher to start a game server for that match.
3. The game server logs in to Nakama with a username starting with `4server4`
   and joins the match. The web app sees it and sends an SDP offer through the
   match (op code 4); the server answers with all its ICE candidates in the SDP.
4. Video and audio flow directly from the game server to the browser. Inputs go
   browser -> Nakama -> game server (op codes 1 and 2).
5. The game server kills itself after 20 s without player.

## Component by component

| Component | State found | Done here | Left to do |
|---|---|---|---|
| Native plugin (`unityplugin/`) | Sources for WebRTC M88; a Linux binary was committed, but with audio disabled | Audio fixed, build script added, binary rebuilt and tested against Chromium | Nothing. Needs glibc 2.34 (Ubuntu 22.04+) and `libx11-6` |
| Unity game server (`Assets/EmuServer`) | Project for Unity 2020.3.8f1, no build | Audio wired, credentials moved to `emuConfig.json` | **Build on the machine** (see below). C# changes are not compiled yet |
| Nakama module (`data-sync/modules`) | Go, Nakama 3.36, hard-coded launcher IP | Launcher address and token from the environment, `go vet` clean | `docker compose up --build` on the machine |
| nginx / compose (`data-sync`) | Hard-coded `pranafun.org` and a container IP | Driven by `.env`; Nakama ports bound to localhost; console password required | Certificate for the host name, firewall |
| Launcher (`launcher-worker`) | No authentication, any argument accepted, ran as root | Token, game file check, worker limit, per-match log file; tested with a fake worker | Run it as a service of a normal user |
| Web app (`arcade-room-js` repository) | Hard-coded key and `neutralstate.net`; lockfile pointing at the defunct taobao npm mirror, so `npm install` failed | Settings from `.env.local`, same-origin by default, stereo Opus requested, lockfile repaired; builds with Node 22. Branch `claude/quirky-davinci-5rdsmw` | Build with the real key and copy `dist` |
| Voice chat (mediasoup) | Client code only (`ConnectionRoomSfu.js`, `AVMedia.vue`), disabled. **No server code in `server-snes`, `arcade-room-js` or `arcade-room`** | URL made configurable | Find the server sources, or rewrite it (see below) |
| Chatbot (`chatbot/`) | Works against Nakama, host hard-coded to `neutralstate.net` | Untouched | Make the host configurable if the bot is wanted |
| Lua modules (`data-sync/modules-lua`) | Previous version of the Go module, unused | Untouched | Can be deleted |

Two stale files at the root, `emu-worker-launcher.js` and `package-lock.json`
(an older copy of the launcher), can be deleted.

## The audio bug

Three independent problems, any of which is enough to ruin the sound:

1. **Reversed copy.** `PushAudioSample` in `custom_audio_device_manager.cc`
   called `std::copy(data.begin(), data.end(), sample)`: it copied the
   uninitialised WebRTC buffer *over the samples of the emulator* instead of
   the opposite. What was sent was whatever the buffer contained.
2. **No buffering, no clock.** The device module held a single 10 ms slot,
   overwritten by every push and read by a 10 ms timer. The emulator produces
   ~533 frames per video frame at 60.1 fps, the C# side re-cut them with a
   `Thread.Sleep(5)` polling loop on a non thread-safe `List<short>`: frames
   were dropped or repeated whenever the two sides were not exactly in phase.
   The sample rate was hard-coded to 32000 Hz while snes9x outputs 32040 Hz,
   a rate that is not a whole number of samples per 10 ms and that the module
   refused (hence the "crash when not 44100 Hz" comment).
3. **Voice processing.** The track was created with default options: echo
   canceller, noise suppression, automatic gain and high-pass filter, all
   designed for speech, were applied to game music. Opus was also negotiated
   in mono at a voice bitrate.

In the last commits the push was commented out on both sides, so the committed
binary streams silence.

The fix:

- the plugin keeps a FIFO, accepts batches of any size at any rate, and
  produces exactly 10 ms of 48 kHz stereo per tick by linear interpolation.
  The resampling ratio is corrected by up to 0.5 % according to the fill level
  of the FIFO (target 60 ms), so there is no drift between the emulator and the
  audio clock, and latency is bounded (250 ms);
- the voice processing is disabled on the track;
- C# pushes each libretro batch directly, with the sample rate reported by the
  core. No thread, no intermediate list;
- the web app adds `stereo=1;sprop-stereo=1;maxaveragebitrate=128000` to the
  Opus line of its offer.

Verification: a harness loaded the rebuilt plugin, answered an offer from
headless Chromium and pushed a 440 Hz (left) / 1000 Hz (right) signal the way
the emulator does (32040 Hz, one burst per frame at 60.0988 fps with up to 6 ms
of jitter). Over 10 s the browser received 440.0 Hz on the left and 1000.0 Hz
on the right at the expected level, signal-to-noise ratio 41.5 / 37.9 dB (Opus),
no click, no silent block. The same harness on the previously committed binary
received silence. Not verified: the C# side, and a real game through the Unity
build.

## Building

### Native plugin

`unityplugin/build-linux.sh` compiles the plugin against the prebuilt
libwebrtc M88 (4324) published by shiguredo-webrtc-build, so the 20 GB Chromium
checkout is not needed. M88 is the version the sources were written for; newer
versions removed APIs the plugin uses (`RTC_FROM_HERE`, `rtc::Thread::Invoke`,
`RTC_LOG(INFO)`, `CreateLocalMediaStream`).

One trap, handled by the script: that libwebrtc embeds Chromium's libc++, built
with the *unstable* libc++ ABI. Compiled with the C++ library of a current
distribution the plugin links without error and then fails at run time (every
SDP is rejected, with an empty error message). The script therefore downloads
clang 11 and the libc++ 10 headers and uses Chromium's ABI flags.

M88 still negotiates with current Chromium (tested with the Chromium shipped
with Playwright in December 2026): VP8 video, Opus audio, DTLS 1.2.

The Windows DLL was not rebuilt. It keeps the old behaviour (no audio), which
only matters when running the server in the Windows editor.

### Unity

- Use **Unity 2020.3 LTS** (the project is at 2020.3.8f1; any 2020.3.x opens it
  without upgrade). The build script uses `BuildOptions.EnableHeadlessMode`,
  removed in 2021.2 in favour of the Dedicated Server target: with a newer LTS,
  `ServerBuild.cs` must be changed to `StandaloneBuildSubtarget.Server` and the
  packages will be upgraded.
- Scripting backend is Mono, so no IL2CPP toolchain is needed. The package
  `com.unity.toolchain.win-x86_64-linux-x86_64` is only for cross-compiling
  from Windows and can be removed from `Packages/manifest.json` on Linux.
- **Risk:** the client scripts in `Assets/Emu/Scripts` (`NakamaSignaler`,
  `GameWorkflow`, ...) use `com.microsoft.mixedreality.webrtc` 2.0.2, fetched
  from a Microsoft Azure registry declared in `Packages/manifest.json`. They
  are in the same assembly as the server scripts, so the server build needs the
  package even though the server does not use it. MixedReality-WebRTC is
  discontinued: if the registry no longer answers, either copy the package from
  an old `Library/PackageCache`, or move the client-only scripts out of the
  server build with an assembly definition.
- Batch mode needs an activated Unity licence on the machine.

## Security notes

- **History.** The Git history contains the old Nakama server key, the
  PostgreSQL and chatbot passwords, two Nakama `.cookie` files, the login of
  the game server, seven commercial ROMs and a save file. The tip is clean
  after this change, the history is not: it has to be rewritten before the
  repository is made public. `arcade-room-js` has the same server key in its
  history.
- All those credentials belong to the old deployments. Use new values
  everywhere; never reuse the old ones.
- The Nakama server key is shipped in the web app: it identifies the client
  application, it does not protect anything.
- **The game server is recognised by its username containing `4server4`.**
  Any player can register such a username and impersonate a game server in a
  match (receive the inputs and the SDP offers of the other players). The
  login is now private, but the check in `match-emulation.go` should compare
  the user id with the id of the real game server account.
- `public_data_set` lets any authenticated user write public storage.
- Nakama's console (7351) is bound to localhost; reach it through an ssh
  tunnel.

## Voice chat (mediasoup)

Only the client survives. It speaks a socket.io protocol on port 8443:
`createRoom`, `join`, `getRouterRtpCapabilities`, `createWebRtcTransport`,
`connectTransport`, `produce`, `consume`, `getProducers`, `producerClosed`,
`exitRoom`, `getMyRoomInfo`, and the events `newProducers` and
`consumerClosed`. This is the protocol of the open-source
"mediasoup-sfu-webrtc-video-rooms" example, which is very likely what the
server was. Resurrecting the feature means:

1. deploying that server (Node, mediasoup 3) with the certificate of the host
   and its UDP port range open;
2. re-enabling the commented `mediasoup-client` code in `ConnectionRoomSfu.js`
   and `AVMedia.vue`, and upgrading `socket.io-client` from 2 to the version
   of the server;
3. setting `VUE_APP_SFU_URL`.

It is independent from the game stream and can be done after the rest works.
