// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.IO;

namespace PowerOCR.Core.Ocr;

// Also compiled into Settings, so both language lists stay the same.
public static class TesseractInstallation
{
    public const string BanglaLanguageTag = "bn";
    public const string BanglaModel = "ben";

    // Text Extractor can run elevated, so never look in PATH or other user-writable folders.
    private static readonly string InstallFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        "Tesseract-OCR");

    public static string ExecutablePath => Path.Combine(InstallFolder, "tesseract.exe");

    public static string DataFolder => Path.Combine(InstallFolder, "tessdata");

    public static bool IsBanglaInstalled()
        => File.Exists(ExecutablePath)
            && File.Exists(Path.Combine(DataFolder, BanglaModel + ".traineddata"));
}
