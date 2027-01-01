// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.VisualStudio.TestTools.UnitTesting;
using PowerOCR.Core.Models;
using PowerOCR.Core.Ocr;

namespace PowerOCR.Core.UnitTests;

[TestClass]
public sealed class TesseractTsvParserTests
{
    private const string Header =
        "level\tpage_num\tblock_num\tpar_num\tline_num\tword_num\tleft\ttop\twidth\theight\tconf\ttext\n";

    [TestMethod]
    public void Parse_GroupsWordsIntoLines()
    {
        const string tsv = Header
            + "1\t1\t0\t0\t0\t0\t0\t0\t400\t200\t-1\t\n"
            + "4\t1\t1\t1\t1\t0\t10\t20\t110\t32\t-1\t\n"
            + "5\t1\t1\t1\t1\t1\t10\t20\t50\t30\t96.5\tআমার\n"
            + "5\t1\t1\t1\t1\t2\t70\t22\t50\t30\t95.1\tসোনার\n"
            + "5\t1\t1\t1\t2\t1\t10\t60\t60\t30\t94.0\tবাংলা\n";

        OcrDocument document = TesseractTsvParser.Parse(tsv);

        Assert.AreEqual(2, document.Lines.Count);
        Assert.AreEqual("আমার সোনার", document.Lines[0].Text);
        Assert.AreEqual(new OcrRect(10, 20, 110, 32), document.Lines[0].Bounds);
        Assert.AreEqual("বাংলা", document.Lines[1].Text);
    }

    [TestMethod]
    public void Parse_KeepsSameLineNumberInDifferentBlocksApart()
    {
        const string tsv = Header
            + "5\t1\t1\t1\t1\t1\t10\t20\t50\t30\t96\tনাম\n"
            + "5\t1\t2\t1\t1\t1\t200\t20\t50\t30\t96\tবয়স\n";

        OcrDocument document = TesseractTsvParser.Parse(tsv);

        Assert.AreEqual(2, document.Lines.Count);
    }

    [TestMethod]
    public void Parse_SplitsTableRowIntoCells()
    {
        const string tsv = Header
            + "5\t1\t1\t1\t1\t1\t10\t20\t50\t30\t96\tমোট\n"
            + "5\t1\t1\t1\t1\t2\t70\t20\t50\t30\t96\tদাম\n"
            + "5\t1\t1\t1\t1\t3\t300\t20\t50\t30\t96\t২৫\n";

        OcrDocument document = TesseractTsvParser.Parse(tsv);

        Assert.AreEqual(2, document.Lines.Count);
        Assert.AreEqual("মোট দাম", document.Lines[0].Text);
        Assert.AreEqual("২৫", document.Lines[1].Text);
    }

    [TestMethod]
    public void Parse_HandlesWindowsLineEndingsAndBlankWords()
    {
        string tsv = (Header
            + "5\t1\t1\t1\t1\t1\t10\t20\t50\t30\t96\tবাংলা\n"
            + "5\t1\t1\t1\t1\t2\t70\t20\t50\t30\t95\t \n").Replace("\n", "\r\n", StringComparison.Ordinal);

        OcrDocument document = TesseractTsvParser.Parse(tsv);

        Assert.AreEqual("বাংলা", document.Words.Single().Text);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(Header)]
    public void Parse_ReturnsEmptyDocumentWhenNoTextWasFound(string tsv)
    {
        Assert.AreEqual(0, TesseractTsvParser.Parse(tsv).Lines.Count);
    }
}
