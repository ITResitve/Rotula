using System.Text;
using Rotula.Core.Elements;
using Rotula.Core.Zpl.Catalog;
using Rotula.Core.Zpl.Import;

namespace Rotula.Tests;

/// <summary>The parser records where each element came from, so an edited element can be patched in place.</summary>
public class ZplSourceSpanTests
{
    [Fact]
    public void Every_element_has_a_span_that_slices_its_own_command_block()
    {
        const string zpl = "^XA\r\n^PW800\r\n^CI28\r\n^FO10,20^A0N,30,30^FDHello^FS\r\n^FO10,60^BY2,2,80^BCN,80,Y,N,N^FD12345^FS\r\n^ZZ raw\r\n^XZ\r\n";
        var parsed = ZplParser.Parse(Encoding.ASCII.GetBytes(zpl));
        var spans = parsed.SourceSpans.Where(s => s.DocumentIndex == 0).OrderBy(s => s.Start).ToList();
        Assert.Equal(parsed.Document.Elements.Count, spans.Count);

        // Walk the spans in file order: each is the exact slice that made that element, and none overlaps the next.
        int at = -1;
        foreach (var element in parsed.Document.Elements)
        {
            var span = Assert.Single(spans, s => s.ElementId == element.Id);
            Assert.InRange(span.Start, 0, span.End);
            Assert.InRange(span.End, span.Start, zpl.Length);
            Assert.True(span.Start >= at, "spans must be in file order and not overlap");
            at = span.End;
            string slice = zpl[span.Start..span.End];
            switch (element)
            {
                case TextElement: Assert.Contains("^FDHello^FS", slice, StringComparison.Ordinal); break;
                case BarcodeElement: Assert.Contains("^BCN,80,Y,N,N", slice, StringComparison.Ordinal); break;
                case RawZplElement: Assert.StartsWith("^ZZ", slice, StringComparison.Ordinal); break;
                default: Assert.Fail("unexpected element " + element.GetType().Name); break;
            }
        }
    }

    [Fact]
    public void Spans_are_document_indexed_for_multi_label_files()
    {
        var parsed = ZplParser.Parse("^XA^PW400^LL200^FO1,1^FDone^FS^XZ^XA^PW400^LL200^FO2,2^FDtwo^FS^XZ");
        Assert.Equal(2, parsed.Documents.Count);
        Assert.Contains(parsed.SourceSpans, s => s.DocumentIndex == 0);
        Assert.Contains(parsed.SourceSpans, s => s.DocumentIndex == 1);
        foreach (var span in parsed.SourceSpans)
        {
            var doc = parsed.Documents[span.DocumentIndex];
            Assert.Contains(doc.Elements, e => e.Id == span.ElementId);
        }
    }

    [Fact]
    public void No_warning_is_added_by_the_span_bookkeeping()
    {
        var clean = ZplParser.Parse("^XA^PW400^LL200^FO1,1^A0N,30,30^FDone^FS^XZ");
        Assert.Empty(clean.Warnings);
        Assert.Single(clean.SourceSpans);
    }
}
