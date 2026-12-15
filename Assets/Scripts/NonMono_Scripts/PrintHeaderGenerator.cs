using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;











//Extra details which are printed on a header when an order is split into prints / batches / printers.
//All of them are optional - a header made without it shows only the basics.
public class PrintHeaderInfo
{
    //"Print 2 of 3"
    public int PrintOrdinal = 1;
    public int PrintsInOrder = 1;

    //"Batch 1 of 4" ( only shown when TotalBatches > 1 ).
    public int BatchNumber = 1;
    public int TotalBatches = 1;

    //Pages ( of the original PDF ) and copies which this batch prints.
    public int PageStart = 1;
    public int PageEnd = 0;
    public int TotalPages = 0;

    public int CopyFrom = 1;
    public int CopyTo = 1;
    public int TotalCopies = 1;

    //e.g. "Printer 2 - Canon MF3010". Empty when the whole order is printed on one printer ( then it isn't shown ).
    public string PrinterLabel = "";
}

public static class PrintHeaderGenerator
{
    //Only ONE header is generated at a time. All headers now share one Edge profile folder, and 2 Edge
    //processes using the same profile would hand over to each other ( instead of each printing its own PDF ).
    static readonly SemaphoreSlim GenerationLock = new SemaphoreSlim(1, 1);

    //How many times Edge is tried before the header is reported as failed.
    const int AttemptCount = 2;

    //How long ( in milliseconds ) one attempt may take before Edge is killed and the attempt counts as failed.
    const int AttemptTimeoutMs = 40000;

    //How often ( in milliseconds ) the header PDF is checked for.
    const int PollIntervalMs = 250;

    //Old files are cleaned up only once each time the app runs.
    static int CleanUpStarted = 0;

    public static Task<string> GenerateAsync
    (
        int UserID,
        string UserName,
        int OrderID,
        int PrintID,
        string PDFName,
        PrintHeaderInfo Info = null
    )
    {
        if (Info == null)
        {
            Info = new PrintHeaderInfo();
        }

        // Access Unity API on the main thread.
        string PersistentDataPath = Application.persistentDataPath;

        return Task.Run(() =>
        {
            GenerationLock.Wait();

            try
            {
                string FolderPath = Path.Combine(
                    PersistentDataPath,
                    "PrintHeaders"
                );

                Directory.CreateDirectory(FolderPath);

                StartCleanUpOnce(FolderPath);

                string BaseName =
                    $"Header_Order{OrderID}_Print{PrintID}_{Guid.NewGuid():N}";

                string HTMLPath = Path.Combine(
                    FolderPath, BaseName + ".html"
                );

                string PDFPath = Path.Combine(
                    FolderPath, BaseName + ".pdf"
                );

                //One profile folder which is reused by every header ( it used to be a brand new folder each time,
                //which made Edge set up a new profile - sync etc. - on every single header ).
                string ProfilePath = Path.Combine(
                    FolderPath, "EdgeProfile"
                );

                string SafeUserName =
                    System.Net.WebUtility.HtmlEncode(UserName ?? "Unknown");

                string SafePDFName =
                    System.Net.WebUtility.HtmlEncode(PDFName ?? "Unknown document");

                string HTML = BuildHeaderHTML(SafeUserName, UserID, OrderID, PrintID, SafePDFName, Info);

                File.WriteAllText(HTMLPath, HTML, new UTF8Encoding(false));

                string EdgePath = FindEdgePath();

                if (string.IsNullOrEmpty(EdgePath))
                {
                    throw new FileNotFoundException(
                        "Microsoft Edge was not found."
                    );
                }

                try
                {
                    Exception LastError = null;

                    for (int Attempt = 1; Attempt <= AttemptCount; Attempt++)
                    {
                        try
                        {
                            RunEdge(EdgePath, ProfilePath, HTMLPath, PDFPath);

                            return PDFPath;
                        }
                        catch (Exception Error)
                        {
                            LastError = Error;

                            //A half written PDF from a failed attempt must never be used.
                            TryDeleteFile(PDFPath);
                        }
                    }

                    throw new Exception(
                        "Header generation failed after " + AttemptCount +
                        " attempts. Last error: " + LastError.Message,
                        LastError
                    );
                }
                finally
                {
                    //The HTML is only needed while Edge is making the PDF.
                    TryDeleteFile(HTMLPath);
                }
            }
            finally
            {
                GenerationLock.Release();
            }
        });
    }




    //Builds the HTML of the header page. Every value which can contain text typed by a person is HTML encoded.
    private static string BuildHeaderHTML
    (
        string SafeUserName,
        int UserID,
        int OrderID,
        int PrintID,
        string SafePDFName,
        PrintHeaderInfo Info
    )
    {
        return $@"<!DOCTYPE html>
<html>
<head>
<meta charset=""utf-8"">
<style>
    @page {{ size: A4; margin: 5mm; }}
    body {{
        font-family: Arial, sans-serif;
        font-size: 10px;
        color: #111;
        margin: 0;
    }}
</style>
</head>
<body>
{OrderID}
</body>
</html>";

        //Commenting this out to save printer ink.
        /*
        StringBuilder Rows = new StringBuilder();

        Rows.Append($"<div class=\"big\">Order #{OrderID}</div>");

        Rows.Append($"<div class=\"field\"><span class=\"label\">Customer:</span> {SafeUserName}</div>");

        string PrintLine = $"Print {Info.PrintOrdinal} of {Info.PrintsInOrder}";

        if (Info.TotalPages > 0)
        {
            PrintLine += $" &middot; {Info.TotalPages} pages";
        }

        Rows.Append($"<div class=\"field\"><span class=\"label\">{PrintLine}</span></div>");

        if (Info.TotalBatches > 1)
        {
            Rows.Append($"<div class=\"field\"><span class=\"label\">Batch {Info.BatchNumber} of {Info.TotalBatches}</span></div>");

            if (Info.PageEnd > 0 && (Info.PageStart > 1 || Info.PageEnd < Info.TotalPages))
            {
                Rows.Append($"<div class=\"field\">Pages {Info.PageStart} - {Info.PageEnd}</div>");
            }

            if (Info.TotalCopies > 1)
            {
                Rows.Append($"<div class=\"field\">Copies {Info.CopyFrom} - {Info.CopyTo} of {Info.TotalCopies}</div>");
            }
        }

        if (!string.IsNullOrEmpty(Info.PrinterLabel))
        {
            string SafePrinter = System.Net.WebUtility.HtmlEncode(Info.PrinterLabel);

            Rows.Append($"<div class=\"field\"><span class=\"label\">{SafePrinter}</span></div>");
        }

        Rows.Append($"<div class=\"field small\">Document: {SafePDFName}</div>");
        Rows.Append($"<div class=\"field small\">User ID: {UserID} &middot; Print ID: {PrintID}</div>");

        return @"<!DOCTYPE html>
<html>
<head>
<meta charset=""utf-8"">
<style>
    @page { size: A4; margin: 18mm; }
    body { font-family: Arial, sans-serif; color: #111; font-size: 16px; }
    .header { border: 2px solid #222; padding: 24px; }
    .big { font-size: 30px; font-weight: bold; border-bottom: 1px solid #999; padding-bottom: 12px; margin-bottom: 8px; }
    .field { margin: 14px 0; }
    .small { font-size: 13px; color: #555; }
    .label { font-weight: bold; }
</style>
</head>
<body>
<div class=""header"">" + Rows.ToString() + @"</div>
</body>
</html>";
        */
    }




    //Runs Edge once. Throws if the header PDF could not be made.
    //
    //Edge does not always exit by itself after writing the PDF ( it was seen writing the file and then staying open
    //until the old 60 second timeout ). So this does not wait for Edge to exit - as soon as the PDF exists and has
    //stopped growing, Edge is killed and the PDF is used.
    private static void RunEdge
    (
        string EdgePath,
        string ProfilePath,
        string HTMLPath,
        string PDFPath
    )
    {
        TryDeleteFile(PDFPath);

        Directory.CreateDirectory(ProfilePath);

        string Arguments =
            "--headless=new " +
            "--disable-gpu " +
            "--disable-extensions " +
            "--disable-sync " +
            "--disable-background-networking " +
            "--no-first-run " +
            "--no-default-browser-check " +
            "--no-pdf-header-footer " +
            $"--user-data-dir=\"{ProfilePath}\" " +
            $"--print-to-pdf=\"{PDFPath}\" " +
            $"\"{new Uri(HTMLPath).AbsoluteUri}\"";

        StringBuilder ErrorOutput = new StringBuilder();

        using (Process EdgeProcess = new Process())
        {
            EdgeProcess.StartInfo.FileName = EdgePath;
            EdgeProcess.StartInfo.Arguments = Arguments;
            EdgeProcess.StartInfo.UseShellExecute = false;
            EdgeProcess.StartInfo.CreateNoWindow = true;
            EdgeProcess.StartInfo.WindowStyle =
                ProcessWindowStyle.Hidden;

            // Capture diagnostic output.
            EdgeProcess.StartInfo.RedirectStandardOutput = true;
            EdgeProcess.StartInfo.RedirectStandardError = true;

            EdgeProcess.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    lock (ErrorOutput)
                    {
                        //Edge prints a lot of unrelated errors, so only the start is kept.
                        if (ErrorOutput.Length < 3000)
                        {
                            ErrorOutput.AppendLine(e.Data);
                        }
                    }
                }
            };

            EdgeProcess.Start();

            EdgeProcess.BeginOutputReadLine();
            EdgeProcess.BeginErrorReadLine();

            Stopwatch Watch = Stopwatch.StartNew();

            long LastLength = -1;
            bool PDFReady = false;
            bool EdgeExitedByItself = false;

            while (Watch.ElapsedMilliseconds < AttemptTimeoutMs)
            {
                bool Exited = EdgeProcess.HasExited;

                long Length = GetFinishedFileLength(PDFPath);

                //The same size twice in a row ( and the file can be opened, i.e. Edge isn't writing it ) = finished.
                if (Length > 0 && (Length == LastLength || Exited))
                {
                    PDFReady = true;

                    break;
                }

                LastLength = Length;

                if (Exited)
                {
                    EdgeExitedByItself = true;

                    break;
                }

                Thread.Sleep(PollIntervalMs);
            }

            int ExitCode = -1;

            if (EdgeExitedByItself)
            {
                try
                {
                    ExitCode = EdgeProcess.ExitCode;
                }
                catch { }
            }

            //Edge ( and everything it started ) is not needed anymore.
            if (!EdgeProcess.HasExited)
            {
                KillProcessTree(EdgeProcess);
            }

            if (PDFReady)
            {
                return;
            }

            string Output;

            lock (ErrorOutput)
            {
                Output = ErrorOutput.ToString();
            }

            if (EdgeExitedByItself)
            {
                throw new Exception(
                    "Edge exited with code " + ExitCode +
                    " without creating a valid header PDF. Output: " + Output
                );
            }

            throw new TimeoutException(
                "Edge did not create the header PDF within " +
                (AttemptTimeoutMs / 1000) + " seconds. " +
                "Executable: " + EdgePath +
                ". Output: " + Output
            );
        }
    }




    //Returns the size of a file only if it exists and nobody is writing to it anymore ( else -1 ).
    private static long GetFinishedFileLength(string FilePath)
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return -1;
            }

            using (FileStream Stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                return Stream.Length;
            }
        }
        catch (IOException)
        {
            return -1;
        }
        catch (UnauthorizedAccessException)
        {
            return -1;
        }
    }




    //Kills a process together with all the processes it started ( Edge starts many ).
    private static void KillProcessTree(Process Target)
    {
        try
        {
            using (Process Killer = new Process())
            {
                Killer.StartInfo.FileName = "taskkill";
                Killer.StartInfo.Arguments = "/PID " + Target.Id + " /T /F";
                Killer.StartInfo.UseShellExecute = false;
                Killer.StartInfo.CreateNoWindow = true;

                Killer.Start();
                Killer.WaitForExit(5000);
            }
        }
        catch { }

        //Fallback, in case taskkill couldn't run.
        try
        {
            if (!Target.HasExited)
            {
                Target.Kill();
                Target.WaitForExit(5000);
            }
        }
        catch { }
    }




    private static void TryDeleteFile(string FilePath)
    {
        try
        {
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }
        }
        catch { }
    }




    //Once per run of the app, in the background:
    //a. Deletes header files ( html / pdf ) which are older than a day - they used to pile up forever.
    //b. Deletes the old "EdgeProfile_<guid>" folders which the previous version left behind.
    private static void StartCleanUpOnce(string FolderPath)
    {
        if (Interlocked.Exchange(ref CleanUpStarted, 1) != 0)
        {
            return;
        }

        Task.Run(() =>
        {
            try
            {
                foreach (string OldFile in Directory.GetFiles(FolderPath, "Header_*"))
                {
                    try
                    {
                        if (File.GetLastWriteTime(OldFile) < DateTime.Now.AddDays(-1))
                        {
                            File.Delete(OldFile);
                        }
                    }
                    catch { }
                }

                foreach (string OldProfile in Directory.GetDirectories(FolderPath, "EdgeProfile_*"))
                {
                    try
                    {
                        Directory.Delete(OldProfile, true);
                    }
                    catch { }
                }
            }
            catch { }
        });
    }




    private static string FindEdgePath()
    {
        string[] Paths =
        {
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ProgramFilesX86),
                "Microsoft", "Edge", "Application", "msedge.exe"
            ),

            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ProgramFiles),
                "Microsoft", "Edge", "Application", "msedge.exe"
            ),

            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Edge", "Application", "msedge.exe"
            )
        };

        foreach (string PathToCheck in Paths)
        {
            if (File.Exists(PathToCheck))
                return PathToCheck;
        }

        return null;
    }




    //Actual Header =
    /*
        string HTML = $@"<!DOCTYPE html>
                            <html>
                            <head>
                            <meta charset=""utf-8"">
                            <style>
                                @page {{ size: A4; margin: 18mm; }}
                                body {{ font-family: Arial, sans-serif; color: #111; font-size: 16px; }}
                                .header {{ border: 2px solid #222; padding: 24px; }}
                                h1 {{ font-size: 26px; margin-top: 0; border-bottom: 1px solid #999; padding-bottom: 12px; }}
                                .field {{ margin: 16px 0; }}
                                .label {{ font-weight: bold; }}
                                .footer {{ margin-top: 28px; font-size: 12px; color: #555; }}
                            </style>
                            </head>
                            <body>
                            <div class=""header"">
                                <h1>PrintPal — Document Header</h1>
                                <div class=""field""><span class=""label"">Customer:</span> {SafeUserName}</div>
                                <div class=""field""><span class=""label"">User ID:</span> {UserID}</div>
                                <div class=""field""><span class=""label"">Order ID:</span> {OrderID}</div>
                                <div class=""field""><span class=""label"">Print ID:</span> {PrintID}</div>
                                <div class=""field""><span class=""label"">Document:</span> {SafePDFName}</div>
                                <div class=""footer"">Generated by PrintPal</div>
                            </div>
                            </body>
                            </html>";
    */
}