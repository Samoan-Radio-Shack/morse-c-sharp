using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Morse;

/// <summary>Input that can't be encoded or decoded. The message is what the user sees.</summary>
public sealed class MorseException(string message) : Exception(message);

/// <summary>
/// Converts text to Morse code and back. Letters are separated by one space, words by " / ".
/// A port of org.tauasa.apps.morse.MorseConverter.
/// </summary>
public static partial class MorseConverter
{
    private static readonly (string Character, string Code)[] Table =
    [
        // Letters
        ("A", ".-"), ("B", "-..."), ("C", "-.-."), ("D", "-.."),
        ("E", "."), ("F", "..-."), ("G", "--."), ("H", "...."),
        ("I", ".."), ("J", ".---"), ("K", "-.-"), ("L", ".-.."),
        ("M", "--"), ("N", "-."), ("O", "---"), ("P", ".--."),
        ("Q", "--.-"), ("R", ".-."), ("S", "..."), ("T", "-"),
        ("U", "..-"), ("V", "...-"), ("W", ".--"), ("X", "-..-"),
        ("Y", "-.--"), ("Z", "--.."),
        // Digits
        ("0", "-----"), ("1", ".----"), ("2", "..---"), ("3", "...--"),
        ("4", "....-"), ("5", "....."), ("6", "-...."), ("7", "--..."),
        ("8", "---.."), ("9", "----."),
        // Punctuation
        (".", ".-.-.-"), (",", "--..--"), ("?", "..--.."),
        ("!", "-.-.--"), ("-", "-....-"), ("/", "-..-."),
        ("@", ".--.-."), ("(", "-.--."), (")", "-.--.-"),
    ];

    private static readonly Dictionary<string, string> Encoding = Table.ToDictionary(p => p.Character, p => p.Code);
    private static readonly Dictionary<string, string> Decoding = Table.ToDictionary(p => p.Code, p => p.Character);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(" {2,}")]
    private static partial Regex Spaces();

    /// <summary>A copy of the table, character to code.</summary>
    public static IReadOnlyDictionary<string, string> EncodeMap => new Dictionary<string, string>(Encoding);

    /// <summary>Encodes plain text. Case doesn't matter, and any run of whitespace is one word break.</summary>
    /// <exception cref="MorseException">The text is blank, or has a character with no code.</exception>
    public static string Encode(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new MorseException("Input text must not be empty.");
        }

        var words = Whitespace().Split(text.Trim().ToUpperInvariant());
        var result = new StringBuilder();
        foreach (var word in words)
        {
            if (result.Length > 0) result.Append(" / ");
            var position = 0;
            // One character as a person sees it, so a letter and its accent stay together.
            var characters = StringInfo.GetTextElementEnumerator(word);
            while (characters.MoveNext())
            {
                var character = characters.GetTextElement();
                position++;
                if (!Encoding.TryGetValue(character, out var code))
                {
                    throw new MorseException(
                        $"Unsupported character: '{character}' (position {position} in word \"{word}\").");
                }
                if (position > 1) result.Append(' ');
                result.Append(code);
            }
        }
        return result.ToString();
    }

    /// <summary>Decodes Morse code: '.' and '-', one space between letters, " / " between words.</summary>
    /// <exception cref="MorseException">The input is blank, or has a sequence with no character.</exception>
    public static string Decode(string? morse)
    {
        if (string.IsNullOrWhiteSpace(morse))
        {
            throw new MorseException("Input Morse code must not be empty.");
        }

        var normalised = Spaces().Replace(morse.Trim(), " ");
        var words = new List<string>();
        foreach (var word in normalised.Split(" / "))
        {
            var text = new StringBuilder();
            foreach (var code in word.Trim().Split(' '))
            {
                if (code.Length == 0) continue;
                if (!Decoding.TryGetValue(code, out var character))
                {
                    throw new MorseException($"Unknown Morse sequence: '{code}'.");
                }
                text.Append(character);
            }
            words.Add(text.ToString());
        }
        return string.Join(" ", words);
    }
}
