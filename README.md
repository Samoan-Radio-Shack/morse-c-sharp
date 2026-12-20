# morse-c-sharp

Converts text to Morse code and back from the command line, and can play it as tones. It's a C# port of [morse](https://github.com/Samoan-Radio-Shack/morse), without the GUI, and runs on macOS, Windows and Linux with .NET 10 or later.

```
$ morse encode "Hello World"
┌─ Input (Text) ────────────────────────────────────────
│  Hello World
├─ Output (Morse) ──────────────────────────────────────
│  .... . .-.. .-.. --- / .-- --- .-. .-.. -..
└────────────────────────────────────────────────────────
```

## Run it

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then, from this folder:

```bash
dotnet run --project src/Morse -- encode "Hello World"
dotnet run --project src/Morse -- decode ".... . .-.. .-.. --- / .-- --- .-. .-.. -.."
dotnet run --project src/Morse -- encode --play "SOS"
dotnet run --project src/Morse -- --help
```

To make one `morse` executable that runs without .NET installed, publish it for your system: `osx-arm64`, `osx-x64`, `win-x64`, `win-arm64`, `linux-x64` or `linux-arm64`.

```bash
dotnet publish src/Morse -c Release -r osx-arm64 --self-contained -p:PublishSingleFile=true -o publish
publish/morse encode "Hello World"
```

## Morse format

`.` is a dot and `-` a dash, one space separates letters, and ` / ` separates words. It knows A to Z in either case, 0 to 9, and `. , ? ! - / @ ( )`. [SPEC.md](SPEC.md) has every rule, and every error message.

## Sound

`--play` plays a 700 Hz tone at about 20 words a minute: through `afplay` on macOS, through Windows' own `PlaySound`, and on Linux through the first of `paplay`, `pw-play`, `aplay`, `play` and `ffplay` it finds. With none of those, it prints a warning and skips the sound.

## Tests

```bash
dotnet test
```

They cover the conversion, the WAV it plays and the command line, and CI runs them on macOS, Ubuntu and Windows. None plays sound.

## License

MIT, as [morse](https://github.com/Samoan-Radio-Shack/morse) is. See [LICENSE](LICENSE).
