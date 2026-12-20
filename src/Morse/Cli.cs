namespace Morse;

/// <summary>The command line: reads the arguments, prints the frame or an error, and returns the exit code.</summary>
public static class Cli
{
    private const int Width = 56;

    private const string Help = """
        ╔══════════════════════════════════════════════════╗
        ║           Morse Code Converter v1.0.0            ║
        ╚══════════════════════════════════════════════════╝

        USAGE:
          morse <command> [options] <input>

        COMMANDS:
          encode    Convert plain text to Morse code
          decode    Convert Morse code to plain text

        OPTIONS:
          --play    Play audio tones while printing output
          --help    Show this help message

        MORSE FORMAT:
          . = dot      - = dash
          (space)  = letter separator
          /        = word separator

        EXAMPLES:
          morse encode "Hello World"
          morse encode --play "SOS"
          morse decode "... --- ..."
          morse decode --play ".... . .-.. .-.. --- / .-- --- .-. .-.. -.."

        SUPPORTED CHARACTERS:
          A-Z, 0-9, and punctuation: . , ? ! - / @ ( )

        """;

    /// <summary>
    /// Runs the command with these arguments. <paramref name="play"/> plays a Morse string; null means
    /// <see cref="MorsePlayer.Play"/>, and the tests pass one that plays nothing.
    /// </summary>
    public static int Run(string[] args, TextWriter output, TextWriter error, Action<string>? play = null)
    {
        play ??= morse => MorsePlayer.Play(morse, error);

        if (args.Length == 0)
        {
            Error(error, "No command specified.");
            output.WriteLine("Run with --help for usage information.");
            return 1;
        }
        if (args[0] is "--help" or "-h")
        {
            output.Write(Help.ReplaceLineEndings("\n"));
            return 0;
        }

        var command = args[0].ToLowerInvariant();
        if (command == "gui")
        {
            Error(error, "morse-c-sharp has no GUI. Use 'encode' or 'decode'.");
            return 1;
        }
        if (command is not ("encode" or "decode"))
        {
            Error(error, $"Unknown command: '{args[0]}'. Expected 'encode' or 'decode'.");
            return 1;
        }

        var wantsPlay = false;
        var words = new List<string>();
        foreach (var arg in args.Skip(1))
        {
            if (arg == "--play")
            {
                wantsPlay = true;
            }
            else if (arg == "--help")
            {
                output.Write(Help.ReplaceLineEndings("\n"));
                return 0;
            }
            else
            {
                words.Add(arg);
            }
        }
        var input = string.Join(" ", words).Trim();
        if (input.Length == 0)
        {
            Error(error, "No input provided.");
            return 1;
        }

        var encoding = command == "encode";
        string result;
        try
        {
            result = encoding ? MorseConverter.Encode(input) : MorseConverter.Decode(input);
        }
        catch (MorseException e)
        {
            Error(error, e.Message);
            return 1;
        }

        Rule(output, $"┌─ Input ({(encoding ? "Text" : "Morse")}) ");
        output.Write($"│  {input}\n");
        Rule(output, $"├─ Output ({(encoding ? "Morse" : "Text")}) ");
        output.Write($"│  {result}\n");
        output.Write("└" + new string('─', Width) + "\n");

        if (wantsPlay)
        {
            output.Write("\n♪ Playing Morse tones...\n");
            output.Flush();
            play(encoding ? result : input);
            output.Write("♪ Done.\n");
        }
        return 0;
    }

    // A heading line, filled with rules to the Java version's width.
    private static void Rule(TextWriter output, string heading) =>
        output.Write(heading + new string('─', Width - heading.Length) + "\n");

    private static void Error(TextWriter error, string message) => error.Write($"ERROR: {message}\n");
}
