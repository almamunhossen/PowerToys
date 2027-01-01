// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PowerOCR.Core.Models;
using PowerOCR.Core.Ocr;
using Windows.Globalization;

namespace PowerOCR.Core.UnitTests;

[TestClass]
public sealed class OcrRecognizerSelectorTests
{
    [TestMethod]
    [DataRow("bn", true)]
    [DataRow("en-US", false)]
    [DataRow("ja", false)]
    public async Task RecognizeAsync_UsesTesseractOnlyForBangla(string languageTag, bool usesTesseract)
    {
        var windows = new FakeRecognizer();
        var tesseract = new FakeRecognizer();
        var selector = new OcrRecognizerSelector(windows, tesseract);
        using var bitmap = new Bitmap(10, 10);

        await selector.RecognizeAsync(bitmap, new Language(languageTag), CancellationToken.None);

        Assert.AreEqual(usesTesseract, tesseract.WasCalled);
        Assert.AreEqual(!usesTesseract, windows.WasCalled);
    }

    private sealed class FakeRecognizer : IOcrRecognizer
    {
        public bool WasCalled { get; private set; }

        public Task<OcrDocument> RecognizeAsync(
            Bitmap bitmap,
            Language language,
            CancellationToken cancellationToken)
        {
            WasCalled = true;
            return Task.FromResult(new OcrDocument([]));
        }
    }
}
