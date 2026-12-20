using System.Buffers.Binary;
using System.Text;

namespace Morse.Tests;

public class MorsePlayerTests
{
    // 44.1 kHz, 16-bit mono: 2 bytes a sample.
    private static int Bytes(int ms) => (int)(44_100 * ms / 1000.0) * 2;

    // The length of the samples, after checking the header around them.
    private static int DataLength(byte[] wav)
    {
        Assert.Equal("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal("WAVEfmt ", Encoding.ASCII.GetString(wav, 8, 8));
        Assert.Equal(16u, BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(16)));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(20)));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(22)));
        Assert.Equal(44_100u, BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(24)));
        Assert.Equal(88_200u, BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(28)));
        Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(32)));
        Assert.Equal(16, BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(34)));
        Assert.Equal("data", Encoding.ASCII.GetString(wav, 36, 4));
        var length = (int)BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(40));
        Assert.Equal(44 + length, wav.Length);
        Assert.Equal(36u + (uint)length, BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(4)));
        return length;
    }

    [Fact] public void ADotIs60Ms() => Assert.Equal(Bytes(60), DataLength(MorsePlayer.WavData(".")));
    [Fact] public void ADashIs180Ms() => Assert.Equal(Bytes(180), DataLength(MorsePlayer.WavData("-")));
    [Fact] public void SymbolsInALetterAre60MsApart() => Assert.Equal(3 * Bytes(60), DataLength(MorsePlayer.WavData("..")));
    [Fact] public void LettersAre180MsApart() => Assert.Equal(2 * Bytes(60) + Bytes(180), DataLength(MorsePlayer.WavData(". .")));
    [Fact] public void WordsAre420MsApart() => Assert.Equal(2 * Bytes(60) + Bytes(420), DataLength(MorsePlayer.WavData(". / .")));

    [Fact]
    public void AToneFadesInAndPeaksAtHalfOfFullScale()
    {
        var wav = MorsePlayer.WavData(".");
        var samples = Enumerable.Range(0, (wav.Length - 44) / 2)
            .Select(i => (int)BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(44 + 2 * i))).ToArray();
        Assert.Equal(0, samples[0]);
        Assert.InRange(samples.Max(Math.Abs), 16_001, 16_384);
    }

    [Fact]
    public void AGapIsSilent()
    {
        var wav = MorsePlayer.WavData(". .");
        Assert.All(wav.AsSpan(44 + Bytes(60), Bytes(180)).ToArray(), b => Assert.Equal(0, b));
    }

    [Fact]
    public void MacOsPlaysWithAfplay() =>
        Assert.Equal(["afplay", "x.wav"], MorsePlayer.PlayerCommand("x.wav", "darwin", _ => false)!);

    [Fact]
    public void LinuxPlaysWithTheFirstPlayerItFinds() =>
        Assert.Equal(["aplay", "-q", "x.wav"],
            MorsePlayer.PlayerCommand("x.wav", "linux", p => p is "aplay" or "ffplay")!);

    [Fact]
    public void WithNoPlayerThereIsNoCommand() => Assert.Null(MorsePlayer.PlayerCommand("x.wav", "linux", _ => false));
}
