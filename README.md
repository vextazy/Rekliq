<p align="center"><img src="branding/logo-1024.png" width="128" alt="Rekliq logo"></p>

# Rekliq

A free Windows program that turns osu! replays into mp4 videos. Drop an `.osr` file, look at the preview, click Render.

[Download](https://github.com/vextazy/Rekliq/releases/latest/download/Rekliq-setup.exe) | [Website](https://vextazy.github.io/Rekliq/) | [Discord](https://discord.gg/sDmQwDGDfn)

![The Rekliq window with a queue of replays and a preview](docs/media/main.png)

## What it does

* Works with replays from osu! and osu!lazer, standard mode only
* Finds your maps and skins, and can download missing maps
* Shows a preview before you render, and lets you cut out one fragment
* Renders a whole queue, also in the background
* Up to 4K, horizontal or vertical, on the graphics card or the processor
* No account, no limits, no watermark

## Install

Rekliq needs 64-bit Windows 10 or 11. Windows may warn you about the installer, because it is not signed with a paid certificate. Click More info, then Run anyway.

The first start downloads the danser engine, about 31 MB.

## Build

1. Install the .NET 8 SDK or newer.
2. Run `dotnet build Rekliq.sln`, then `dotnet test Rekliq.sln`.
3. Run `dotnet publish src/App -c Release -r win-x64 --self-contained -o publish`.

## Thanks

Replays are rendered by [danser](https://github.com/Wieku/danser-go) by Wieku, licensed under GPL 3.0. Rekliq downloads version 0.11.0 from its official releases on the first start. Everything else Rekliq uses is listed in [Licenses.txt](src/App/Assets/Licenses.txt).

## License

Copyright (C) 2026 vextazy. Rekliq is free software under the [GNU General Public License 3.0](LICENSE). You may change and share it, as long as you keep this notice and share your source code under the same license.

Rekliq is not made or endorsed by osu! or ppy Pty Ltd.
