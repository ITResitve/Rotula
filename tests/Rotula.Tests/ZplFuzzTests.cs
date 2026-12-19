using System.Text;
using Rotula.Core.Zpl;
using Rotula.Core.Zpl.Import;

namespace Rotula.Tests;

/// <summary>
/// Deterministic fuzzing of the ZPL reader and writer. Seeds are fixed so a failure is reproducible: the assertion
/// message carries the seed and the offending input.
/// </summary>
public class ZplFuzzTests
{
    private const int Seed = 20261219;

    // Valid-looking fragments of every kind: commands with and without parameters, field data, variable placeholders,
    // hex escapes, encodings, comments, stored-graphic downloads, stray control characters and non-ASCII text.
    private static readonly string[] Tokens =
    {
        "^XA", "^XZ", "^FO10,10", "^FT30,40", "^FS", "^FD", "^FDHello^FS", "^A0N,30,30", "^A@N,20,20,E:ARIAL.TTF",
        "^CF0,30", "^CWQ,E:ARIAL.TTF", "^BY2,3,80", "^BCN,100,Y,N,N", "^BQN,2,4", "^BX2,4,200,200", "^GB200,100,3",
        "^GD80,20", "^GE200,100,5", "^GS", "^SN12,1,1,1", "^SF1", "^FC1,1,1", "^FH", "\\5E", "\\26", "\\_", "_FF",
        "^CI28", "^CI0", "^FX a comment ^FS", "^FS^FS", "{{NAME}}", "{{NAME=default}}", "^FN1", "^FP", "^FR",
        "^MMT", "^MTT", "^MNW", "^PW800", "^LL203", "^LH0,0", "^LT0", "^LS10", "^PQ2", "^PR3", "^MD15", "^PMY",
        "^DFR:FORM.ZPL", "^XFR:FORM.ZPL", "^XGR:LOGO.GRF,10,10", "~DGR:LOGO.GRF,8,2,FF00FF00",
        "^GF", "^GFA,8,8,2,FF00FF00", "^IMR:LOGO.GRF", "^ILR:LOGO.GRF", "^IR", "^RF", "^ID", "^SO", "^SL", "^SP",
        "^", "~", "^Z", "~Z", "^F", "^FO", "^A", "^GF,", "^FD~^_", "\0", "\u0001", "\u001b", "\u00e9", "\u20ac",
        "abcdef", "1234567890", "\n", "\r\n", " ", ",", ",,,", "0", "-1", "999999999999999999999999", "NaN",
    };

    [Fact]
    public void Random_token_soup_never_throws_and_generates_reparseable_zpl()
    {
        var rng = new Random(Seed);
        int roundTripped = 0;
        for (int sample = 0; sample < 120; sample++)
        {
            var sb = new StringBuilder();
            if (rng.Next(5) != 0) sb.Append("^XA");
            int pieces = rng.Next(1, 30);
            for (int p = 0; p < pieces; p++) sb.Append(Tokens[rng.Next(Tokens.Length)]);
            if (rng.Next(5) != 0) sb.Append("^XZ");
            string input = sb.ToString();

            try
            {
                var first = ZplParser.Parse(input);
                Assert.NotNull(first.Document);
                var generated = ZplGenerator.Generate(first.Document);
                var second = ZplParser.Parse(generated.Zpl);
                Assert.NotNull(second.Document);
                _ = ZplGenerator.Generate(second.Document);
                roundTripped++;
            }
            catch (Exception ex) when (ex is not Xunit.Sdk.XunitException)
            {
                Assert.Fail($"Seed {Seed}, sample {sample}: {ex.GetType().Name}: {ex.Message}\nInput: {Escape(input)}");
            }
        }
        Assert.True(roundTripped == 120, $"Only {roundTripped} of 120 random labels went through parse/generate/reparse.");
    }

    [Fact]
    public void Random_and_mutated_bytes_never_throw()
    {
        var rng = new Random(Seed + 1);
        string fixturePath = Path.Combine(ZplParserTestSupport.FixturesDir(), "import", "legacy_gb_bars_code128.zpl");
        byte[] source = File.ReadAllBytes(fixturePath);
        int generated = 0;

        for (int sample = 0; sample < 160; sample++)
        {
            byte[] bytes;
            if (sample % 2 == 0)
            {
                bytes = new byte[rng.Next(0, 300)];
                rng.NextBytes(bytes);
            }
            else
            {
                bytes = (byte[])source.Clone();
                int edits = rng.Next(1, 8);
                for (int e = 0; e < edits && bytes.Length > 0; e++)
                {
                    int at = rng.Next(bytes.Length);
                    switch (rng.Next(4))
                    {
                        case 0: bytes[at] = (byte)rng.Next(256); break;
                        case 1: bytes[at] = (byte)"^~, _\\{}$:0"[rng.Next(11)]; break;
                        case 2: bytes = bytes[..at]; break;
                        default: bytes = [.. bytes[..at], (byte)rng.Next(256), .. bytes[at..]]; break;
                    }
                }
            }

            try
            {
                var parsed = ZplParser.Parse(bytes);
                Assert.NotNull(parsed.Document);
                var zpl = ZplGenerator.Generate(parsed.Document);
                _ = ZplParser.Parse(zpl.Zpl);
                generated++;
            }
            catch (Exception ex) when (ex is not Xunit.Sdk.XunitException)
            {
                Assert.Fail($"Seed {Seed + 1}, sample {sample}: {ex.GetType().Name}: {ex.Message}\nBytes: {Convert.ToHexString(bytes)}");
            }
        }
        Assert.Equal(160, generated);
    }

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace("\0", "\\0").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
}
