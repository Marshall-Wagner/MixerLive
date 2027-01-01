# MixerLive

A small audio mixer for Windows, laid out like Voicemeeter Banana: 3 hardware + 2 virtual
input strips feeding 3 hardware (A1-A3) + 2 virtual (B1-B2) output buses, with gate, compressor, EQ,
routing buttons, faders, mute/solo/mono and OBS-style meters. It adds what Banana lacks:

* hi-res output up to 32-bit 768 kHz in WASAPI exclusive mode (Banana also plays in exclusive mode, but
  its engine tops out at 192 kHz)
* a parametric EQ on every output and on microphones that loads EQ presets saved as .txt files from
  PEQdB, AutoEq, REW or Equalizer APO (Equalizer APO itself does not need to be installed)
* KEYS, a keyboard-click suppressor for microphones
* import of your Voicemeeter Banana settings
* a sign-in task that Windows' *Startup apps* switch cannot silently turn off

![MixerLive's main window: 5 input strips on top, 5 output buses below, with the Orange color theme](images/main-window.png)

MixerLive talks to devices through WASAPI, Windows' own audio API, so it installs no driver and devices
can be unplugged and plugged back in while it runs. There is no ASIO support: WASAPI exclusive mode skips
the Windows mixer the same way ASIO does, without needing a driver from the device's maker.

> **Status: early release (0.2).** Used daily on two Windows 11 PCs (25H2 / 26H2 builds): a desktop with a
> PreSonus Studio 24c interface and an Audio-Technica AT2040 microphone, for gaming, OBS recording and voice
> chat, and a laptop (built-in mic to headphones). Other hardware has barely been tested yet, so please
> report problems under *Issues*.
>
> MixerLive is an independent project. It is **not affiliated with or endorsed by VB-Audio**, the maker of
> Voicemeeter and VB-CABLE.

### Why I made MixerLive

With the newer Windows 11 versions (25H2 and 26H2), Voicemeeter Banana stopped starting with Windows when
I turned my PC on. Uninstalling it and installing the latest version from VB-Audio's website did not fix
that. This was the main reason I made MixerLive. MixerLive starts through a Task Scheduler sign-in task
instead, and that has worked on my PC since.

MixerLive was also meant to get rid of the performance problems and other issues I had with Banana. See
[Performance](#performance) below for what changed on my PC.

### Hi-res audio: FiiO KA15 at 768 kHz

Windows' Sound settings let the FiiO KA15 USB DAC run at up to 32-bit 384 kHz in shared mode. MixerLive
opens it in exclusive mode and drives it at its full 32-bit 768 kHz. That was checked on a real KA15.
Other DACs that support higher rates than Windows offers in shared mode should behave the same, but have
not been tested.

| Mode | Sample rate (FiiO KA15) | Latency | What happens to the audio |
|---|---|---|---|
| Windows shared mode | Up to 32-bit 384 kHz | Higher (mixed by Windows) | Windows mixes and resamples it |
| MixerLive exclusive mode | Up to 32-bit 768 kHz | Lower (no Windows mixer) | MixerLive's own 32-bit float mix, EQ and resampling |

The screenshot below shows the FiiO control panel reporting 768000 Hz while MixerLive drives the KA15 in
exclusive mode. In shared mode Windows stops at 384 kHz.

![FiiO KA15 running at 768000 Hz via MixerLive's exclusive WASAPI](images/fio-ka15-768khz.png)

### Compatibility with games

Some games go completely silent when the playback device they use is set to 32-bit 384 kHz in Windows
(seen with a FiiO KA15 and a FiiO Q1 Mk2). These titles produce no sound with that setting:

* Battlefield 1942
* Battlefield 3
* Battlefield 4
* Hotline Miami
* Hotline Miami 2: Wrong Number
* THE FINALS

It is mostly older games (released in 2015 or earlier). Many newer games, and older ones that kept getting
updates for years, play sound normally at that setting. THE FINALS (2023) is the one newer game on the list.

With MixerLive they work and the DAC still runs at its full rate: games play into `Voicemeeter Input`, which
you leave at a format games handle (for example 24-bit 48 or 192 kHz), and MixerLive converts that audio and
drives the DAC at 768 kHz in exclusive mode.

### Performance

* The mixer thread sleeps on a high-resolution timer between blocks instead of spinning on the CPU, so it
  leaves processor time to games and to Windows' own audio engine. It uses 0.5 % of one core at 48 kHz and
  7.5 % at 768 kHz on a desktop Ryzen 9.
* In a 17-hour run, memory use and handle counts did not grow.

From my own use: while Voicemeeter Banana was running on my PC, games had frame-pacing problems and even
basic tasks felt sluggish. Since switching to MixerLive (with Voicemeeter installed but closed), games run
smoothly and Discord feels noticeably quicker. That's one PC and not a controlled test, so I can't say
exactly what caused it, but the difference was easy to notice.

## Download and first start

**Requirements:** Windows 11 x64 (Windows 10 x64 should work but is untested). Nothing else to install:
the download contains everything it needs.

1. Download `MixerLive.exe` from the [latest release](../../releases/latest).
2. Put it in a folder where it can stay, for example `Documents\MixerLive\`. The sign-in task points at
   this location, so don't run it from the Downloads folder if you plan to delete files from there.
3. Double-click it. The program is not code-signed, so Windows may show *"Windows protected your PC"*:
   click **More info**, then **Run anyway**. This appears once.
4. If you are coming from Voicemeeter, close it first (right-click its tray icon, then Exit). On first start MixerLive
   offers to import `Documents\Voicemeeter\VoicemeeterBanana_LastSettings.xml`, the file Banana rewrites
   with your current settings. You see a preview of every strip and bus, including whether each device was
   found, before anything is applied. You can repeat this at any time with **Import Voicemeeter settings...**
   (any saved `.xml` works).
5. Check the device boxes. Hardware inputs and A1-A3 come from the import. Virtual input 1/2 default to
   `Voicemeeter Input` / `Voicemeeter AUX Input`, and B1 defaults to VB-CABLE's `CABLE Input`.
6. Tick **Run at Windows sign-in** in the status bar. MixerLive then starts hidden in the tray at sign-in.
   Left-click the tray icon to open the mixer, close the window to hide it again.

Settings are saved automatically after every change to `%APPDATA%\MixerLive\`. Each save is written to
the disk right away, and the save before it is kept as a backup (`profile.json.bak` and `settings.json.bak`).
If the PC loses power while MixerLive is saving and the newest file is damaged, MixerLive loads the backup
at the next start and tells you.

## Virtual devices: what you need

MixerLive does not install a virtual audio driver. It uses virtual devices that are already on your PC:

| What for | Device | Where it comes from |
|---|---|---|
| Apps and games play **into** the mixer (virtual inputs, e.g. a SYSTEM strip) | `Voicemeeter Input`, `Voicemeeter AUX Input` | Installing [Voicemeeter Banana](https://vb-audio.com/Voicemeeter/banana.htm). The devices keep working while Voicemeeter itself is closed: apps play into them and MixerLive picks the sound up by loopback. Any other virtual playback device works too. |
| Other apps **record** from the mixer (virtual outputs B1/B2, e.g. your processed microphone for Discord, games or OBS) | `CABLE Input`. Apps record from `CABLE Output` | [VB-CABLE](https://vb-audio.com/Cable/) (free), or any other virtual cable |

So if you are switching from Voicemeeter: **keep Voicemeeter installed, just don't run it.** Uninstalling
it removes `Voicemeeter Input`. VB-Audio's software is donationware. If you rely on their devices, consider
supporting them.

Keep Windows' *default playback device* set to `Voicemeeter Input` (as with Banana) so every app lands on
the SYSTEM strip, and send your real speakers or headphones from bus A1.

## What you get

| Area | MixerLive |
|---|---|
| Inputs | 3 hardware strips (any recording device) + 2 virtual strips (loopback of a playback device) |
| Outputs | A1-A3 to any playback device, B1-B2 to a virtual cable's playback side |
| Per strip | fader with a dB scale and editable dB and volume % boxes, mute, solo, mono, A1/A2/A3/B1/B2 routing, gate + compressor + parametric EQ + **KEYS** keyboard-click suppressor (hardware strips), bass/mid/treble (virtual strips), exclusive mode (hardware strips), level meter |
| Per bus | fader with a dB scale and editable dB and volume % boxes, DEVICE slider for the output device's own volume (A1-A3), mute, mono, exclusive mode, parametric EQ with preamp: 6 cells per channel in Voicemeeter's layout, up to 32 after importing an EQ file, level meter |
| Engine | 32-bit float processing at 44.1, 48, 96, 192, 384 or 768 kHz. Sample rate, buffer size (in samples), latency and resampler all live in one **Audio settings...** window. Drift-corrected ring buffers per device |
| Resampler | **Best**: 128-tap Kaiser-windowed sinc, passband flat to ±0.001 dB, images and aliases below -119 dB. **Fast**: 4-point Hermite for weak CPUs |
| Devices | hot-plug aware: a missing device shows *Waiting for device* and binds when it appears, and a device that disappears or is taken by another program is bound again automatically |
| Startup | **Run at Windows sign-in** registers a per-user Task Scheduler logon task (8 s delay, normal priority, no time limit) |
| Import | Voicemeeter Banana settings (`VoicemeeterBanana_LastSettings.xml` or any saved `.xml`): devices, labels, routing, faders, mute/solo/mono, gate, comp, strip EQ, bus EQ. EQ presets as .txt files (`Preamp:` / `Filter N: ON PK Fc ... Gain ... Q ...` lines, as written by PEQdB, AutoEq, REW and Equalizer APO) |
| Profiles | **Save profile as...** exports the whole mixer plus the audio settings to one `.json` file. **Load profile...** loads it and asks before applying audio settings that differ from yours. Lock and tray preferences stay on the PC |
| Meters | OBS-style: a bar per channel from -60 to 0 dBFS over a dark green / yellow / red background (yellow from -20, red from -9), dB scale every 6 dB, a peak-hold line that stays for 2 s. The number on top is the loudest peak of the last 2 s and turns red at 0.0 dBFS or more (clipping). Strip meters are pre-fader, bus meters show what goes to the device, and a bus without a device is not mixed and reads silence |
| Lock | **Lock** button in the top bar (and *Lock settings* in the tray menu), like Voicemeeter's *Lock GUI* |
| Theme | **Theme...** in the status bar: **Dark** (default, yellow highlights), **Dark with a color** (near-black. Edges, faders, headings and buttons that are on take the color. Presets: Blue, Red, Purple, Green, Teal, Orange and Pink, or any `#RRGGBB` code), **Light**, or **Match Windows** (Dark or Light, following *Settings > Personalization > Colors > Choose your mode*). Text is kept readable (at least 4.5:1 contrast) whatever color you pick. With a red, buttons that are on light up white so MUTE stays the only red button. Changes show while you pick, title bars included. The meter colors are the same in every theme. Not affected by Lock, since it never touches the audio |
| Footprint | mixer thread on a desktop Ryzen 9: 0.5 % of one core at 48 kHz, 3.6 % at 384 kHz, 7.5 % at 768 kHz with the Best resampler (3 % with Fast) |

The screenshots in this README use the Orange and Purple presets of **Dark with a color**. A fresh install
starts with the yellow **Dark** theme.

![The Theme window with Dark with a color selected and the Purple preset picked](images/theme-window.png)

### What it does not do

* No virtual audio driver of its own (see above), no ASIO driver API, VBAN, MIDI mapping, macro buttons,
  recorder, or Potato-only features.
* Shared-mode end-to-end latency is about 60 ms (Low), 80 ms (Normal) or 150 ms (Safe). Exclusive mode
  removes the Windows mixer from a device's path and uses the driver's own 3-20 ms buffer.
* Don't run it at the same time as Voicemeeter: both would play to the same outputs. MixerLive shows a
  warning banner with a *Close Voicemeeter* button when it detects Voicemeeter running.

## Hi-res DACs, exclusive mode and headphone EQ

Windows' Sound settings only offer shared-mode formats up to 384 kHz, and
some games break when the device they play to is set above 24-bit 192 kHz. Voicemeeter solved half of
that: games play to the virtual input at a safe format and Voicemeeter drives the DAC, but Voicemeeter's
own engine stops at 192 kHz. MixerLive keeps the game-safe virtual input and adds **EXCL** on each bus:
the bus opens the device in WASAPI exclusive mode and writes the driver's native PCM format directly, for
example 32-bit 768 kHz on a FiiO KA15, which Windows never offers in shared mode.

To set up a USB DAC:

1. Click **Audio settings...** (bottom left), set **Sample rate** to e.g. `768 kHz` and click OK (the engine restarts). The DAC
   gets the engine rate in exclusive mode, so to run the DAC at 768 kHz the engine must run at 768 kHz.
2. On bus A1, pick your DAC and turn **EXCL** on. The status line under the device box reports what the driver
   accepted, e.g. `exclusive · 32-bit PCM 768 kHz · 10 ms buffer`. If it says the device is in use, close
   whatever holds it.
3. Leave `Voicemeeter Input` in Sound settings at the format your games like (24-bit 48 or 192 kHz).
   MixerLive converts whatever comes in.
4. For headphone EQ, open **EQ...** on bus A1, click **Import EQ file (.txt)...** and pick the `.txt`
   preset for your headphones (any parametric EQ file, e.g. from PEQdB, AutoEq or REW). The preamp comes along. The EQ
   runs inside the mixer on that bus only, so a B1 recording stays untouched. If you used Equalizer APO
   before: exclusive streams bypass Windows' effect chain, so Equalizer APO cannot act on that device any
   more, and **Use active Equalizer APO config** copies whatever it currently runs (`config.txt` and its
   `Include:` files) into the bus EQ.

Games, Spotify and Discord deliver 44.1/48 kHz audio, so the DAC plays upsampled material
either way. What changes is that the DAC runs at its native maximum and the Windows mixer is out of the
path. At 768 kHz Windows refuses to convert the loopback captures, so MixerLive resamples them itself
(see *Resampler quality*). Exclusive mode also means no other program can use that device while MixerLive
holds it. If another program takes it (e.g. a player in ASIO/exclusive mode), the bus goes silent and
re-binds a few seconds after the device is free again.

Hardware inputs have the same **EXCL** button: the microphone is read in its native format with the
driver's smallest buffer (loopback strips cannot be exclusive, Windows does not allow it).

## Microphone: EQ, KEYS and sending it to games

Hardware input strips have the same parametric EQ as the buses (**EQ** on/off, **EQ...** to edit it or load
a `.txt` EQ preset). So a microphone can have its own EQ while the headphone output
keeps a different one. With **MONO** on, the left cells shape the whole signal.

**KEYS** is a keyboard-click suppressor. A keystroke is a burst of high-frequency sound that rises within
a fraction of a millisecond, much faster than speech. The suppressor listens for that and turns the input
down by 24 dB for a few hundredths of a second each time, with 3 ms of look-ahead so the click's start is
caught too. It works on sudden clicks only and has no trained noise model. Chat partners hear far less typing,
but hard consonants (t, k, s) spoken while typing can get clipped a little. It runs before the gate, so
the gate no longer opens on keystrokes.

Games and chat programs take the microphone from Windows, not from MixerLive. For them to hear the
processed microphone, send it through a virtual cable: install VB-CABLE, set bus **B1** to `CABLE Input`,
light **B1** on the microphone strip (and turn off A1 unless you want to hear yourself), then pick
`CABLE Output` as the microphone in the game, Discord or OBS.

## Volume controls

| Control | What it changes | Notes |
|---|---|---|
| Fader + **dB** box | the mixer's gain for that strip or bus | -inf (off) to +12 dB. Type a value and press Enter, or use the mouse wheel or the Up/Down keys: ±1 dB, Ctrl ±0.1 dB. Double-click the fader for 0 dB. |
| **%** box next to it | the same gain, shown as loudness % | 100 % = 0 dB, 50 % = half as loud (-10 dB), 25 % = -20 dB, 10 % is about -33 dB, 0 % = off, up to 230 % (+12 dB). Wheel or Up/Down keys: ±2 %, Ctrl ±0.5 %. |
| **DEVICE** slider (A1-A3) | the output device's own volume, the same slider as in Windows Sound settings | On USB DACs this is usually the DAC's hardware volume, so it also works in exclusive mode. Grayed out when a device without hardware volume runs in exclusive mode. |

Windows' volume keys and taskbar slider act on the *default playback device*, normally `Voicemeeter
Input`, not on the device behind bus A1. Use the bus controls for the headphones or speakers.

## Audio settings: rate, buffer size and latency

All engine settings live in one place, **Audio settings...** at the bottom left, laid out like a sound
card's control panel:

| Setting | What it does |
|---|---|
| **Sample rate** | the rate the mixer runs at (44.1 to 768 kHz). Match your DAC's exclusive-mode rate |
| **Buffer size** | audio the mixer handles at a time, in samples (power-of-two sizes between 1 and 25 ms, plus the 5 ms default) |
| **Latency** | safety margin for every device: Low = least delay, Normal, Safe = fewest crackles |
| **Resampler** | Best (recommended) or Fast, see *Resampler quality* |

![The Audio settings window at 768 kHz, with the format and latency of each open device in the Status box](images/audio-settings.png)

The Status box lists every open device with the format it runs at (bit depth and sample rate) and the
resulting input and output latency in samples and milliseconds. With **EXCL** the format is the one
MixerLive opened the device with: the mixer's sample rate at the highest bit depth the driver accepts. If
the driver refuses that rate, MixerLive uses the highest rate the driver does accept and resamples.
Without EXCL it is the format set for that device in Windows' Sound settings. If Windows does not report
that format, only the sample rate is shown. A smaller buffer or Latency Low means less delay but a higher
chance of crackles. What works depends on your hardware. **Show expert settings** exposes the individual buffers that Latency chooses:

| Setting | What it is | Preset Low / Normal / Safe |
|---|---|---|
| Input buffer | captured audio kept ahead of the mixer, per input strip | 12 / 20 / 40 ms |
| Output buffer | mixed audio kept ahead of each output stream | 20 / 25 / 50 ms |
| Windows output buffer | buffer requested from Windows for shared-mode outputs | 15 / 20 / 40 ms |
| Device buffer (exclusive) | buffer requested from the driver for EXCL inputs and outputs. The driver's minimum wins if larger | at least 3 / 10 / 20 ms |

Input latency is roughly the device's buffer + input buffer + mixer block, and output latency is roughly
output buffer + the device's buffer. Driver and USB delays come on top. Shared-mode inputs always arrive in 10 ms packets, so
an input buffer below about 12 ms only helps with EXCL inputs. All of this restarts the engine, is saved
with your settings and travels inside exported profiles.

## Resampler quality

Every device runs on its own clock, so every stream passes through an interpolator that trims ±0.2 % of
drift and, when a device cannot run at the engine rate, converts the rate.

| | Best (default) | Fast |
|---|---|---|
| Method | 128-tap Kaiser-windowed sinc (β = 10), 128 phases with linear blending, SIMD over stereo frames. The kernel is stretched when down-sampling so it also anti-aliases | 4-point Hermite cubic |
| Passband at 48 kHz, 1 / 15 / 19 kHz | 0.000 / 0.000 / -0.001 dB | 0 / -0.3 / -2.8 dB |
| Images when up-sampling 48 to 192 kHz | -119 to -124 dB | -29 to -56 dB |
| Alias of a 60 kHz tone when down-sampling 192 to 48 kHz | -124 dB | 0 dB (no filter) |
| CPU, mixer thread, 5 streams at 768 kHz | 7.5 % of one core | 3 % |

The figures come from `tests/MixerLive.Tests/ResamplerTests.cs`, which runs sine tones through the real
code path and reads levels with a windowed single-bin DFT.

## Locking the mixer

Click **Lock** in the top bar, or tick *Lock settings* in the tray menu. While locked, strips and buses
ignore clicks, the mouse wheel and the keyboard. *Stop engine*, the import/load buttons and the status-bar
check boxes are grayed out. *Audio settings...* still opens read-only: you can see the settings and the
Status box but can't change them. Meters, *Restart engine*, *Save profile as...*, *Theme...*, *Logs* and *Exit*
keep working. The lock is saved, so the mixer comes back locked after a restart.

If you lock from the tray while *Audio settings...* or an EQ window is open, that window turns read-only
too. Changes in *Audio settings...* that you have not applied with OK are dropped.

## Troubleshooting

* **A strip or bus says "Cannot open ..."**: another program has the device in exclusive mode (Voicemeeter in
  KS/ASIO mode does this), or exclusive mode is disabled in the device's Windows properties. MixerLive
  retries every few seconds.
* **Crackles**: set **Latency** to *Safe* or pick a bigger **Buffer size** in Audio settings, or check the
  per-channel *buffer resyncs* counter under the fader: a steadily rising count means the device clock is
  wandering more than 0.2 %.
* **No sound from apps**: make sure Windows' default playback device is `Voicemeeter Input` and that the
  SYSTEM strip has A1 lit. The SYSTEM meter should move when something plays.
* **Equalizer APO's headphone EQ stopped working after turning on EXCL**: this is expected. Load the same `.txt`
  into the bus EQ (see above).
* **Doesn't start at sign-in**: open Task Scheduler, task *MixerLive*. It runs under your account 8 seconds
  after sign-in. If you moved `MixerLive.exe`, untick and re-tick **Run at Windows sign-in**.
* **Voicemeeter's own "run at startup" stopped working at some point**: Windows 11 can switch startup
  shortcuts off in *Settings > Apps > Startup* (and some updates reset that list). MixerLive avoids this
  by using a Task Scheduler task instead.
* Logs: `%APPDATA%\MixerLive\logs\` (button **Logs** in the status bar). Please attach the day's log when
  reporting a problem.

## Uninstalling

1. Untick **Run at Windows sign-in** (this removes the sign-in task).
2. Exit MixerLive from the tray icon and delete `MixerLive.exe`.
3. Optionally delete `%APPDATA%\MixerLive\` (settings, profile and logs).

## Command line

| Switch | Effect |
|---|---|
| `--minimized` | start in the tray without showing the window (used by the sign-in task) |
| `--import <file.xml>` | import a Voicemeeter settings file, save it as the active profile, then start |
| `--profile <file.json>` | start with a specific MixerLive profile instead of the saved one |
| `--rate <hz>` | engine sample rate for this session (not saved unless changed in the UI) |
| `--resampler fast\|best` | interpolator for this session |
| `--block <ms>` | mixer block length for this session (1-50 ms) |
| `--lock` | start with the mixer locked (saved only if you change the lock in the UI) |
| `--selftest [seconds]` | no UI: open all devices, run the engine, print a per-channel report, exit (also written to `%APPDATA%\MixerLive\selftest-report.txt`) |
| `--test-instance` | run next to an already running MixerLive. The saved profile and settings are never written |
| `--snapshot <file.png>` | debug: render the window off-screen to a PNG after 5 s and exit (implies `--test-instance`) |
| `--open-audio-settings` | debug: with `--snapshot`, also render the Audio settings window to `<file>.audio-settings.png` |
| `--open-eq <0-4>` | debug: open the EQ window of bus A1..B2 after start |

## Building from source

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download).

* `build-release.cmd` builds the self-contained release `dist\MixerLive.exe`.
* `dotnet build` builds everything, `dotnet test` runs the unit tests, and `MixerLive.exe --selftest 10`
  exercises the real audio path on your devices.

### How it works

The audio engine is written from scratch in C# on .NET 10. The signal flow:

```
mic / line in --WASAPI capture--+                              +--WASAPI render--> A1  DAC (shared or exclusive)
Voicemeeter Input --loopback----+  ring buffers with drift     |                   A2  2nd device
Voicemeeter AUX Input --loopback+  correction (±0.2 % max)     +--WASAPI render--> A3
                                v                              |
                     mixer thread (MMCSS "Pro Audio")          +--WASAPI render--> B1  CABLE Input
                     strip DSP -> routing matrix -> bus DSP ---+                   B2
```

* The mixer thread (5 ms blocks by default) runs at MMCSS "Pro Audio" priority and waits on a
  high-resolution waitable timer between blocks, because a spinning real-time thread would take time from
  games and from Windows' own audio engine. Devices that are not connected are bound through
  device-change notifications, plus a probe every 2 minutes.
* Every device gets its own thread and WASAPI stream. Shared mode asks Windows to convert to float32 at the
  engine rate (`AUTOCONVERTPCM`), with a software fallback when the driver refuses. Exclusive mode probes
  the driver for the widest PCM format at the engine rate (32-bit, 24-in-32, 24, 16-bit; stereo then
  mono), falls back from 768 kHz down to 8 kHz, and follows WASAPI's buffer-alignment and device-period rules.
* Each stream has its own lock-free ring buffer, so the other devices keep running when one disappears.
  The reader resamples (windowed sinc or Hermite) under a slow PI controller that learns the clock drift
  between devices. It works in milliseconds, so it behaves the same at 48 and 768 kHz.
* DSP: RBJ biquads (EQ), stereo-linked gate with hold, feed-forward soft-knee compressor with auto
  make-up, transient (keyboard-click) suppressor with look-ahead, click-free gain ramps. EQ cells use
  Voicemeeter's type numbering; Equalizer APO's PK/LS/LSC/HS/HSC/LP/HP/NO/BP map onto them.
* The Voicemeeter importer is a tolerant tag scanner rather than a strict XML parser because Banana's
  auto-saved file is not always well-formed (it can contain a duplicated opening tag).

```
src/MixerLive.Core    engine (Audio/), DSP (Audio/Dsp/), model + JSON store (Model/),
                      Voicemeeter + Equalizer APO importers (Import/), logon task (Startup/), Voicemeeter detection (Compat/)
src/MixerLive.App     WPF UI, tray icon, dialogs
tests/MixerLive.Tests xunit: importers, device-name matching, ring/drift control, resampler, DSP, meters, settings
```

## License and credits

MixerLive is released under the [MIT License](LICENSE). It uses [NAudio](https://github.com/naudio/NAudio)
(MIT) and the .NET runtime (MIT). See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
