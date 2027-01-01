// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using PowerOCR.Core.Models;
using Windows.Globalization;

namespace PowerOCR.Core.Ocr;

/// <summary>
/// Reads Bangla with the user's own Tesseract installation, because Windows has no Bangla OCR pack.
/// </summary>
public sealed class TesseractOcrRecognizer : IOcrRecognizer
{
    // Treat the image as one block of text. The default mode often finds nothing in a single word.
    private const string SingleBlockMode = "6";

    public async Task<OcrDocument> RecognizeAsync(
        Bitmap bitmap,
        Language language,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        ArgumentNullException.ThrowIfNull(language);

        if (!TesseractInstallation.IsBanglaInstalled())
        {
            throw new InvalidOperationException("Tesseract or its Bangla data is not installed.");
        }

        using var image = new MemoryStream();
        bitmap.Save(image, ImageFormat.Png);
        image.Position = 0;

        string tsv = await RunTesseractAsync(image, cancellationToken);
        return TesseractTsvParser.Parse(tsv);
    }

    private static async Task<string> RunTesseractAsync(Stream image, CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = CreateStartInfo() };
        process.Start();

        try
        {
            // Read both outputs while writing the image, otherwise a full pipe can block Tesseract.
            Task<string> output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);

            await image.CopyToAsync(process.StandardInput.BaseStream, cancellationToken);
            process.StandardInput.Close();
            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"Tesseract failed with exit code {process.ExitCode}: {await error}");
            }

            return await output;
        }
        finally
        {
            // Still running only when the capture was cancelled or the image could not be sent.
            if (!process.HasExited)
            {
                process.Kill();
            }
        }
    }

    private static ProcessStartInfo CreateStartInfo()
    {
        var startInfo = new ProcessStartInfo(TesseractInstallation.ExecutablePath)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
        };

        string[] arguments =
        [
            "stdin",
            "stdout",
            "--tessdata-dir",
            TesseractInstallation.DataFolder,
            "-l",
            TesseractInstallation.BanglaModel,
            "--psm",
            SingleBlockMode,
            "-c",
            "tessedit_create_tsv=1",
        ];

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }
}
