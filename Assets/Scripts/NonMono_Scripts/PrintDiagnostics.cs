using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;


//A black box recorder for the "printer is out of paper" investigation. It only WATCHES - it never changes how anything prints.
//
//When a print request starts ( see Capture ), it records, with timestamps, everything Windows says about the printer and
//its queue for the next RunSeconds:
//
//  - every change of the printer's status flags ( Win32PrintSpooler.GetPrinterStatus ) and of every job in the queue
//    ( status flags, status text, pages printed / total ), checked every SampleMilliseconds;
//  - PowerShell snapshots ( Get-Printer, Get-PrintJob and the WMI Win32_Printer object, which carries
//    DetectedErrorState = "No Paper" on printers whose driver reports it ) at a few moments after the request.
//
//Everything goes into one text file per capture: <persistentDataPath>/PrintDiagnostics/<time>_<printer>.log
//( and the same lines appear in the Unity log with the prefix [PrintDiag] ).
//
//If a capture is already running for that printer when another print request starts ( the 2nd print of the test ),
//the request is written into the SAME file as a marker, so the two requests can be compared side by side.


/*
public static class PrintDiagnostics
{
    //Set to false to switch the recorder off.
    public static bool Enabled = true;

    private const int SampleMilliseconds = 250;
    private const int HeartbeatSeconds = 10;

    //How long one capture runs ( a new print request extends it again ).
    private const int RunSeconds = 90;

    //Seconds after the capture started ( or was extended ) when the PowerShell snapshots are taken.
    private static readonly int[] SnapshotAtSeconds = { 0, 6, 15, 30, 55, 85 };


    private class Session
    {
        public string PrinterName;
        public string FilePath;
        public DateTime StartUtc;
        public DateTime EndUtc;
        public readonly object FileLock = new object();
    }

    private static readonly Dictionary<string, Session> Active = new Dictionary<string, Session>();
    private static readonly object ActiveLock = new object();



    //Call this on the MAIN thread at the moment a print request is about to be sent to a printer.
    public static void Capture(string PrinterName, string Label)
    {
        if (!Enabled || string.IsNullOrEmpty(PrinterName))
            return;

        try
        {
            Session Existing = null;

            lock (ActiveLock)
            {
                if (Active.TryGetValue(PrinterName, out Existing) && DateTime.UtcNow < Existing.EndUtc)
                {
                    Existing.EndUtc = DateTime.UtcNow.AddSeconds(RunSeconds);
                }
                else
                {
                    Existing = null;
                }
            }

            if (Existing != null)
            {
                Write(Existing, $"########## NEW PRINT REQUEST: {Label} ##########");

                Session Joined = Existing;
                Task.Run(() => Snapshot(Joined, "right after the new request started"));

                return;
            }

            string Folder = Path.Combine(Application.persistentDataPath, "PrintDiagnostics");
            Directory.CreateDirectory(Folder);

            string SafePrinter = MakeSafe(PrinterName);

            Session Created = new Session();

            Created.PrinterName = PrinterName;
            Created.StartUtc = DateTime.UtcNow;
            Created.EndUtc = DateTime.UtcNow.AddSeconds(RunSeconds);
            Created.FilePath = Path.Combine(Folder, $"{DateTime.Now:yyyyMMdd_HHmmss}_{SafePrinter}.log");

            lock (ActiveLock)
            {
                Active[PrinterName] = Created;
            }

            Write(Created, $"=== CAPTURE STARTED for '{PrinterName}' ===");
            Write(Created, $"########## PRINT REQUEST: {Label} ##########");

            UnityEngine.Debug.Log($"[PrintDiag] Recording to {Created.FilePath}");

            Task.Run(() => SampleLoop(Created));
            Task.Run(() => SnapshotLoop(Created));
        }
        catch (Exception Exception)
        {
            UnityEngine.Debug.LogWarning("[PrintDiag] Could not start: " + Exception.Message);
        }
    }



    //------------------------------------------------------------------
    // Sampling
    //------------------------------------------------------------------

    private static void SampleLoop(Session Session)
    {
        string LastSignature = null;
        DateTime LastWrite = DateTime.MinValue;

        try
        {
            while (DateTime.UtcNow < Session.EndUtc)
            {
                string Signature;
                string Detail;

                Describe(Session.PrinterName, out Signature, out Detail);

                bool Changed = Signature != LastSignature;
                bool HeartbeatDue = (DateTime.UtcNow - LastWrite).TotalSeconds >= HeartbeatSeconds;

                if (Changed)
                {
                    Write(Session, "CHANGE  " + Detail);

                    LastSignature = Signature;
                    LastWrite = DateTime.UtcNow;
                }
                else if (HeartbeatDue)
                {
                    Write(Session, "same    " + Detail);

                    LastWrite = DateTime.UtcNow;
                }

                Thread.Sleep(SampleMilliseconds);
            }
        }
        catch (Exception Exception)
        {
            Write(Session, "SAMPLER ERROR: " + Exception.Message);
        }
        finally
        {
            Write(Session, "=== CAPTURE ENDED ===");

            lock (ActiveLock)
            {
                Session Current;

                if (Active.TryGetValue(Session.PrinterName, out Current) && Current == Session)
                    Active.Remove(Session.PrinterName);
            }
        }
    }



    //One line which says everything the spooler API tells us right now.
    //Signature = the same text without the things which change all the time.
    private static void Describe(string PrinterName, out string Signature, out string Detail)
    {
        StringBuilder Sig = new StringBuilder();
        StringBuilder Det = new StringBuilder();

        Win32PrintSpooler.PrinterStatusInfo Printer = Win32PrintSpooler.GetPrinterStatus(PrinterName);

        if (Printer.Success)
        {
            string Text = $"PRINTER status=0x{Printer.Status:X} [{PrinterFlagNames(Printer.Status)}]";

            Sig.Append(Text);
            Det.Append(Text);
        }
        else
        {
            string Text = "PRINTER status unreadable: " + Printer.Message;

            Sig.Append(Text);
            Det.Append(Text);
        }

        List<Win32Structures.JOB_INFO_1> Jobs = Win32PrintSpooler.GetJobs(PrinterName);

        string Count = $" | JOBS={Jobs.Count}";

        Sig.Append(Count);
        Det.Append(Count);

        foreach (Win32Structures.JOB_INFO_1 Job in Jobs)
        {
            string Text =
                $" | #{Job.JobId} '{Path.GetFileName(Job.Document ?? "")}' " +
                $"status=0x{Job.Status:X} [{JobFlagNames(Job.Status)}] " +
                $"text='{Job.StatusString}' pages={Job.PagesPrinted}/{Job.TotalPages}";

            Sig.Append(Text);
            Det.Append(Text);
        }

        Signature = Sig.ToString();
        Detail = Det.ToString();
    }



    //------------------------------------------------------------------
    // PowerShell snapshots ( Get-Printer, Get-PrintJob, WMI )
    //------------------------------------------------------------------

    private static void SnapshotLoop(Session Session)
    {
        try
        {
            foreach (int Seconds in SnapshotAtSeconds)
            {
                while (DateTime.UtcNow < Session.EndUtc && (DateTime.UtcNow - Session.StartUtc).TotalSeconds < Seconds)
                    Thread.Sleep(200);

                if (DateTime.UtcNow >= Session.EndUtc)
                    return;

                Snapshot(Session, $"{Seconds}s after the capture started");
            }
        }
        catch (Exception Exception)
        {
            Write(Session, "SNAPSHOT LOOP ERROR: " + Exception.Message);
        }
    }



    private static void Snapshot(Session Session, string When)
    {
        try
        {
            string Name = Session.PrinterName.Replace("'", "''");

            string Script =
                "$ErrorActionPreference='SilentlyContinue';" +
                $"'--- Get-Printer ---';Get-Printer -Name '{Name}' | Select-Object Name,PrinterStatus,JobCount,PortName,DriverName | Format-List | Out-String -Width 200;" +
                $"'--- Get-PrintJob ---';Get-PrintJob -PrinterName '{Name}' | Select-Object Id,DocumentName,JobStatus,PagesPrinted,TotalPages,SubmittedTime | Format-List | Out-String -Width 200;" +
                $"'--- WMI Win32_Printer ---';Get-CimInstance Win32_Printer -Filter \"Name='{Name}'\" | " +
                "Select-Object PrinterStatus,PrinterState,DetectedErrorState,ExtendedDetectedErrorState,ExtendedPrinterStatus,WorkOffline,Availability,ErrorCleared,ErrorInformation | Format-List | Out-String -Width 200;";

            string Encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(Script));

            using (Process PowerShell = new Process())
            {
                PowerShell.StartInfo.FileName = "powershell.exe";
                PowerShell.StartInfo.Arguments = "-NoProfile -NonInteractive -EncodedCommand " + Encoded;
                PowerShell.StartInfo.UseShellExecute = false;
                PowerShell.StartInfo.CreateNoWindow = true;
                PowerShell.StartInfo.RedirectStandardOutput = true;
                PowerShell.StartInfo.RedirectStandardError = true;

                PowerShell.Start();

                //Read both streams without blocking on either.
                Task<string> Output = PowerShell.StandardOutput.ReadToEndAsync();
                Task<string> Errors = PowerShell.StandardError.ReadToEndAsync();

                if (!PowerShell.WaitForExit(25000))
                {
                    try { PowerShell.Kill(); } catch { }

                    Write(Session, $"SNAPSHOT ( {When} ): PowerShell took more than 25 s and was stopped.");
                    return;
                }

                Write(Session, $"SNAPSHOT ( {When} ):\n" + Output.Result.Trim() + (string.IsNullOrWhiteSpace(Errors.Result) ? "" : "\n[stderr] " + Errors.Result.Trim()));
            }
        }
        catch (Exception Exception)
        {
            Write(Session, $"SNAPSHOT ( {When} ) failed: " + Exception.Message);
        }
    }



    //------------------------------------------------------------------
    // Helpers
    //------------------------------------------------------------------

    private static void Write(Session Session, string Text)
    {
        string Line = $"[{DateTime.Now:HH:mm:ss.fff}] {Text}";

        try
        {
            lock (Session.FileLock)
            {
                File.AppendAllText(Session.FilePath, Line + "\r\n");
            }
        }
        catch { }

        UnityEngine.Debug.Log("[PrintDiag] " + Text);
    }


    private static string MakeSafe(string Name)
    {
        StringBuilder Safe = new StringBuilder();

        foreach (char Letter in Name)
            Safe.Append(char.IsLetterOrDigit(Letter) ? Letter : '_');

        return Safe.ToString();
    }


    private static string PrinterFlagNames(int Status)
    {
        if (Status == 0)
            return "none";

        return Names
        (
            Status,
            new[]
            {
                0x1, 0x2, 0x4, 0x8, 0x10, 0x20, 0x40, 0x80, 0x100, 0x200, 0x400, 0x800, 0x1000,
                0x2000, 0x4000, 0x8000, 0x10000, 0x20000, 0x40000, 0x80000, 0x100000, 0x200000,
                0x400000, 0x800000, 0x1000000
            },
            new[]
            {
                "PAUSED", "ERROR", "PENDING_DELETION", "PAPER_JAM", "PAPER_OUT", "MANUAL_FEED", "PAPER_PROBLEM",
                "OFFLINE", "IO_ACTIVE", "BUSY", "PRINTING", "OUTPUT_BIN_FULL", "NOT_AVAILABLE", "WAITING",
                "PROCESSING", "INITIALIZING", "WARMING_UP", "TONER_LOW", "NO_TONER", "PAGE_PUNT",
                "USER_INTERVENTION", "OUT_OF_MEMORY", "DOOR_OPEN", "SERVER_UNKNOWN", "POWER_SAVE"
            }
        );
    }


    private static string JobFlagNames(int Status)
    {
        if (Status == 0)
            return "none";

        return Names
        (
            Status,
            new[]
            {
                0x1, 0x2, 0x4, 0x8, 0x10, 0x20, 0x40, 0x80, 0x100, 0x200, 0x400, 0x800, 0x1000, 0x2000, 0x4000
            },
            new[]
            {
                "PAUSED", "ERROR", "DELETING", "SPOOLING", "PRINTING", "OFFLINE", "PAPEROUT", "PRINTED",
                "DELETED", "BLOCKED_DEVQ", "USER_INTERVENTION", "RESTART", "COMPLETE", "RETAINED", "RENDERING_LOCALLY"
            }
        );
    }


    private static string Names(int Value, int[] Bits, string[] Labels)
    {
        List<string> Found = new List<string>();

        for (int Index = 0; Index < Bits.Length; Index++)
        {
            if ((Value & Bits[Index]) != 0)
                Found.Add(Labels[Index]);
        }

        return Found.Count == 0 ? "unknown bits" : string.Join("|", Found);
    }
}
*/