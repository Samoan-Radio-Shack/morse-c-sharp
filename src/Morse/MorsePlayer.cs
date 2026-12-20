using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Morse;

/// <summary>
/// Plays Morse code as a 700 Hz tone at about 20 words a minute. It writes the tones to a temporary WAV
/// file and plays it: with afplay on macOS, with the Windows PlaySound call on Windows, and with the first
/// of paplay, pw-play, aplay, play or ffplay found on Linux and other systems.
/// A port of org.tauasa.apps.morse.MorsePlayer.
/// </summary>
public static partial class MorsePlayer
{
    private const int SampleRate = 44_100;
    private const double Frequency = 700;
    private const double Amplitude = 0.5;
    private const int DotMs = 60;
    private const int DashMs = DotMs * 3;
    private const int SymbolGapMs = DotMs;
    private const int LetterGapMs = DotMs * 3;
    private const int WordGapMs = DotMs * 7;
    private const int RampMs = 10;

    private static int Samples(int ms) => (int)(SampleRate * ms / 1000.0);

    /// <summary>A whole WAV file, header and 16-bit mono samples at 44.1 kHz, for a Morse string.</summary>
    public static byte[] WavData(string morse)
    {
        using var pcm = new MemoryStream();
        var words = morse.Split(" / ");
        for (var w = 0; w < words.Length; w++)
        {
            if (w > 0) Silence(pcm, WordGapMs);
            var letters = words[w].Trim().Split(' ');
            for (var l = 0; l < letters.Length; l++)
            {
                if (l > 0) Silence(pcm, LetterGapMs);
                var code = letters[l];
                for (var s = 0; s < code.Length; s++)
                {
                    if (s > 0) Silence(pcm, SymbolGapMs);
                    if (code[s] == '.') Tone(pcm, DotMs);
                    else if (code[s] == '-') Tone(pcm, DashMs);
                }
            }
        }

        using var wav = new MemoryStream();
        using (var writer = new BinaryWriter(wav, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("RIFF"u8);
            writer.Write((uint)(36 + pcm.Length));
            writer.Write("WAVEfmt "u8);
            writer.Write(16u);
            writer.Write((ushort)1);              // PCM
            writer.Write((ushort)1);              // mono
            writer.Write((uint)SampleRate);
            writer.Write((uint)(SampleRate * 2)); // bytes a second
            writer.Write((ushort)2);              // bytes a sample
            writer.Write((ushort)16);             // bits a sample
            writer.Write("data"u8);
            writer.Write((uint)pcm.Length);
            writer.Write(pcm.ToArray());
        }
        return wav.ToArray();
    }

    private static void Tone(Stream pcm, int ms)
    {
        var total = Samples(ms);
        var ramp = Samples(RampMs);
        Span<byte> sample = stackalloc byte[2];
        for (var i = 0; i < total; i++)
        {
            var envelope = i < ramp ? (double)i / ramp : i > total - ramp ? (double)(total - i) / ramp : 1.0;
            var value = Amplitude * envelope * Math.Sin(2 * Math.PI * Frequency * i / SampleRate);
            var bits = (short)(value * short.MaxValue);
            sample[0] = (byte)(bits & 0xFF);
            sample[1] = (byte)((bits >> 8) & 0xFF);
            pcm.Write(sample);
        }
    }

    private static void Silence(Stream pcm, int ms) => pcm.Write(new byte[Samples(ms) * 2]);

    /// <summary>
    /// The program and arguments that play a WAV file on macOS ("darwin") or another system that isn't
    /// Windows, or null when there's none. <paramref name="exists"/> says whether a program is on the PATH.
    /// </summary>
    public static string[]? PlayerCommand(string path, string platform, Func<string, bool> exists)
    {
        if (platform == "darwin") return ["afplay", path];
        if (exists("paplay")) return ["paplay", path];
        if (exists("pw-play")) return ["pw-play", path];
        if (exists("aplay")) return ["aplay", "-q", path];
        if (exists("play")) return ["play", "-q", path];
        if (exists("ffplay")) return ["ffplay", "-nodisp", "-autoexit", "-loglevel", "quiet", path];
        return null;
    }

    private static bool OnPath(string program) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(dir => File.Exists(Path.Combine(dir, program)));

    /// <summary>
    /// Plays a Morse string and waits until it ends. Returns false, with a warning on
    /// <paramref name="err"/>, when there's no way to play it.
    /// </summary>
    public static bool Play(string morse, TextWriter err)
    {
        var path = Path.Combine(Path.GetTempPath(), $"morse-{Guid.NewGuid():N}.wav");
        try
        {
            File.WriteAllBytes(path, WavData(morse));
            if (OperatingSystem.IsWindows())
            {
                if (PlaySound(path, IntPtr.Zero, SndFilename | SndSync | SndNoDefault)) return true;
                err.WriteLine("Warning: Audio unavailable (PlaySound failed). --play will be skipped.");
                return false;
            }

            var command = PlayerCommand(path, OperatingSystem.IsMacOS() ? "darwin" : "other", OnPath);
            if (command is null)
            {
                err.WriteLine("Warning: No audio player found (tried paplay, pw-play, aplay, play and ffplay). "
                              + "--play will be skipped.");
                return false;
            }
            var start = new ProcessStartInfo(command[0]) { UseShellExecute = false };
            foreach (var argument in command.Skip(1)) start.ArgumentList.Add(argument);
            try
            {
                using var player = Process.Start(start)!;
                player.WaitForExit();
                if (player.ExitCode == 0) return true;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // Not there after all: the warning below says so.
            }
            err.WriteLine($"Warning: Audio unavailable ({command[0]} didn't play the tones). --play will be skipped.");
            return false;
        }
        finally
        {
            File.Delete(path);
        }
    }

    private const uint SndSync = 0x0000;
    private const uint SndNoDefault = 0x0002;
    private const uint SndFilename = 0x00020000;

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PlaySound(string sound, IntPtr module, uint flags);
}
