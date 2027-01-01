// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using PowerOCR.Core.Models;

namespace PowerOCR.Core.Ocr;

internal static class TesseractTsvParser
{
    // level, page, block, paragraph, line, word, left, top, width, height, confidence, text
    private const int ColumnCount = 12;
    private const string WordLevel = "5";

    // A gap wider than this many line heights starts a new table cell.
    private const double CellGapInLineHeights = 2;

    public static OcrDocument Parse(string tsv)
    {
        List<OcrLineData> lines = tsv
            .Split('\n')
            .Select(row => row.TrimEnd('\r').Split('\t', ColumnCount))
            .Where(IsWord)
            .GroupBy(columns => (Page: columns[1], Block: columns[2], Paragraph: columns[3], Line: columns[4]), ParseWord)
            .SelectMany(SplitAtWideGaps)
            .ToList();

        return new OcrDocument(lines);
    }

    private static bool IsWord(string[] columns)
        => columns.Length == ColumnCount
            && columns[0] == WordLevel
            && !string.IsNullOrWhiteSpace(columns[11]);

    private static OcrWordData ParseWord(string[] columns)
        => new(
            columns[11].Trim(),
            new OcrRect(
                ParseNumber(columns[6]),
                ParseNumber(columns[7]),
                ParseNumber(columns[8]),
                ParseNumber(columns[9])));

    // Tesseract returns a table row as one line, but table capture expects one line per cell.
    private static IEnumerable<OcrLineData> SplitAtWideGaps(IEnumerable<OcrWordData> row)
    {
        List<OcrWordData> words = row.ToList();
        double maximumGap = words.Max(word => word.Bounds.Height) * CellGapInLineHeights;
        int start = 0;

        for (int i = 1; i < words.Count; i++)
        {
            if (words[i].Bounds.X - words[i - 1].Bounds.Right > maximumGap)
            {
                yield return CreateLine(words.GetRange(start, i - start));
                start = i;
            }
        }

        yield return CreateLine(words.GetRange(start, words.Count - start));
    }

    private static OcrLineData CreateLine(List<OcrWordData> words)
    {
        string text = string.Join(' ', words.Select(word => word.Text));
        OcrRect bounds = words.Select(word => word.Bounds).Aggregate((left, right) => left.Union(right));
        return new OcrLineData(text, bounds, words);
    }

    private static double ParseNumber(string value)
        => double.Parse(value, CultureInfo.InvariantCulture);
}
