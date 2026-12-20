namespace Morse.Tests;

// The cases from the Java version's MorseConverterTest, then a few more.
public class MorseConverterTests
{
    [Fact] public void EncodesSingleLetter() => Assert.Equal(".-", MorseConverter.Encode("A"));
    [Fact] public void EncodesWord() => Assert.Equal("... --- ...", MorseConverter.Encode("SOS"));
    [Fact] public void EncodesMultipleWords() => Assert.Equal(".... .. / - .... . .-. .", MorseConverter.Encode("HI THERE"));
    [Fact] public void EncodesLowerCase() => Assert.Equal(".-", MorseConverter.Encode("a"));
    [Fact] public void EncodesDigits() => Assert.Equal(".---- ..--- ...--", MorseConverter.Encode("123"));
    [Fact] public void EncodesPunctuation() => Assert.Equal(".-.-.-", MorseConverter.Encode("."));

    [Fact]
    public void RefusesAnUnsupportedCharacterNamingWhereItIs() =>
        Assert.Equal("Unsupported character: '#' (position 1 in word \"#WORLD\").",
            Assert.Throws<MorseException>(() => MorseConverter.Encode("Hello #World")).Message);

    [Fact]
    public void RefusesBlankText() =>
        Assert.Equal("Input text must not be empty.",
            Assert.Throws<MorseException>(() => MorseConverter.Encode("   ")).Message);

    [Fact] public void DecodesSingleCode() => Assert.Equal("A", MorseConverter.Decode(".-"));
    [Fact] public void DecodesWord() => Assert.Equal("SOS", MorseConverter.Decode("... --- ..."));
    [Fact] public void DecodesMultipleWords() => Assert.Equal("HI THERE", MorseConverter.Decode(".... .. / - .... . .-. ."));
    [Fact] public void DecodesDigits() => Assert.Equal("123", MorseConverter.Decode(".---- ..--- ...--"));

    [Fact]
    public void RefusesAnUnknownCode() =>
        Assert.Equal("Unknown Morse sequence: '..---.'.",
            Assert.Throws<MorseException>(() => MorseConverter.Decode("..---.")).Message);

    [Fact]
    public void RefusesBlankMorse() =>
        Assert.Equal("Input Morse code must not be empty.",
            Assert.Throws<MorseException>(() => MorseConverter.Decode("")).Message);

    [Theory]
    [InlineData("HELLO WORLD")]
    [InlineData("MEETING AT 3PM")]
    public void RoundTrips(string text) => Assert.Equal(text, MorseConverter.Decode(MorseConverter.Encode(text)));

    [Fact]
    public void TreatsAnyWhitespaceBetweenWordsAsOneBreak() =>
        Assert.Equal("- .-- --- / .-- --- .-. -.. ...", MorseConverter.Encode("  two\t\n words  "));

    [Fact]
    public void IgnoresExtraSpacesInMorse() => Assert.Equal("SOS I", MorseConverter.Decode("  ...   ---   ...  /  ..  "));

    [Fact]
    public void NamesALetterOutsideTheTable() =>
        Assert.Equal("Unsupported character: 'Ñ' (position 1 in word \"Ñ\").",
            Assert.Throws<MorseException>(() => MorseConverter.Encode("ñ")).Message);

    [Fact]
    public void HasFortyFiveCharactersEachWithItsOwnCode()
    {
        var map = MorseConverter.EncodeMap;
        Assert.Equal(45, map.Count);
        Assert.Equal(45, map.Values.Distinct().Count());
        foreach (var (character, code) in map)
        {
            Assert.Equal(character, MorseConverter.Decode(code));
        }
    }
}
