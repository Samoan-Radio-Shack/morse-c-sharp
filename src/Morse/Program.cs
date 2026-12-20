// morse: converts text to Morse code and back, and can play it as tones.
// A command-line port of https://github.com/Samoan-Radio-Shack/morse.

using System.Text;

Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
var output = Console.Out;
var exitCode = Morse.Cli.Run(args, output, Console.Error);
output.Flush();
return exitCode;
