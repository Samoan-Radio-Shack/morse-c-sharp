namespace Morse.Tests;

public class CliTests
{
    private static (int Code, string Out, string Err, List<string> Played) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var played = new List<string>();
        var code = Cli.Run(args, output, error, played.Add);
        return (code, output.ToString(), error.ToString(), played);
    }

    [Fact]
    public void EncodePrintsTheJavaVersionsFrameWithTheWordsJoined()
    {
        var (code, output, error, _) = Run("encode", "Hello", "World");
        Assert.Equal(0, code);
        Assert.Equal("""
            ┌─ Input (Text) ────────────────────────────────────────
            │  Hello World
            ├─ Output (Morse) ──────────────────────────────────────
            │  .... . .-.. .-.. --- / .-- --- .-. .-.. -..
            └────────────────────────────────────────────────────────

            """.ReplaceLineEndings("\n"), output);
        Assert.Equal("", error);
    }

    [Fact]
    public void DecodeIsNotCaseSensitiveAndPlaysTheInputAsTyped()
    {
        var (code, output, _, played) = Run("DECODE", "-- --- .-. ... .", "--play");
        Assert.Equal(0, code);
        Assert.Equal("""
            ┌─ Input (Morse) ───────────────────────────────────────
            │  -- --- .-. ... .
            ├─ Output (Text) ───────────────────────────────────────
            │  MORSE
            └────────────────────────────────────────────────────────

            ♪ Playing Morse tones...
            ♪ Done.

            """.ReplaceLineEndings("\n"), output);
        Assert.Equal(["-- --- .-. ... ."], played);
    }

    [Fact]
    public void EncodePlaysTheMorse() => Assert.Equal(["... --- ..."], Run("encode", "--play", "sos").Played);

    [Fact]
    public void WithoutPlayNothingPlays() => Assert.Empty(Run("encode", "sos").Played);

    [Theory]
    [InlineData("decode|..---.", "ERROR: Unknown Morse sequence: '..---.'.\n")]
    [InlineData("encode|ab#", "ERROR: Unsupported character: '#' (position 3 in word \"AB#\").\n")]
    [InlineData("translate|x", "ERROR: Unknown command: 'translate'. Expected 'encode' or 'decode'.\n")]
    [InlineData("gui", "ERROR: morse-c-sharp has no GUI. Use 'encode' or 'decode'.\n")]
    [InlineData("encode|--play", "ERROR: No input provided.\n")]
    // The arguments are separated by "|".
    public void FailuresPrintOnlyTheErrorAndExit1(string args, string message)
    {
        var (code, output, error, played) = Run(args.Split('|'));
        Assert.Equal(1, code);
        Assert.Equal("", output);
        Assert.Equal(message, error);
        Assert.Empty(played);
    }

    [Fact]
    public void NoCommandPointsAtHelp()
    {
        var (code, output, error, _) = Run();
        Assert.Equal(1, code);
        Assert.Equal("ERROR: No command specified.\n", error);
        Assert.Equal($"Run with --help for usage information.{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("encode|--help|x")]
    public void HelpPrintsTheUsage(string args)
    {
        var (code, output, _, _) = Run(args.Split('|'));
        Assert.Equal(0, code);
        Assert.Contains("USAGE:\n  morse <command> [options] <input>\n", output);
    }
}
