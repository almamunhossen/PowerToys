// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Drawing;
using PowerOCR.Core.Models;
using Windows.Globalization;

namespace PowerOCR.Core.Ocr;

/// <summary>
/// Sends Bangla to Tesseract and every other language to Windows OCR.
/// </summary>
public sealed class OcrRecognizerSelector : IOcrRecognizer
{
    private readonly IOcrRecognizer _windows;
    private readonly IOcrRecognizer _tesseract;

    public OcrRecognizerSelector(IOcrRecognizer windows, IOcrRecognizer tesseract)
    {
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(tesseract);
        _windows = windows;
        _tesseract = tesseract;
    }

    public Task<OcrDocument> RecognizeAsync(
        Bitmap bitmap,
        Language language,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(language);

        bool isBangla = language.LanguageTag.Equals(
            TesseractInstallation.BanglaLanguageTag,
            StringComparison.OrdinalIgnoreCase);
        IOcrRecognizer recognizer = isBangla ? _tesseract : _windows;
        return recognizer.RecognizeAsync(bitmap, language, cancellationToken);
    }
}
