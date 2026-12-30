// WindowsPrinterDiscovery.cs
// Finds the printers installed on THIS Windows computer by calling the Windows spooler
// (winspool.drv) directly. It replaces the old GET /printers2 server route, which only
// worked while the backend ran on the stationery's own PC (it used PowerShell).
//
// Produces the same Scene1Backend.PrinterInfo objects as before:
// name, status, isDefault, driverName, portName, PPM,
// supportsColorPrinting, supportsDoubleSidedPrinting.
//
// Works in the Editor and in standalone Windows builds. On any other platform it returns
// an empty list.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

public static class WindowsPrinterDiscovery
{
    // Printers whose names contain one of these words are virtual (no paper), so they are
    // never offered to the stationery. Same list as the old routes/printers.js.
    static readonly string[] VirtualPrinterKeywords =
    {
        "Print to PDF",
        "OneNote",
        "XPS",
        "Fax",
        "PDFCreator",
        "CutePDF",
        "Adobe PDF",
        "Microsoft Print to PDF",
        "Microsoft XPS Document Writer",
        "Send To OneNote"
    };

    // Removes a trailing " (Copy 2)" so duplicates of one printer can be detected.
    static readonly Regex CopySuffix =
        new Regex(@"\s*\(Copy\s*\d+\)$", RegexOptions.IgnoreCase);


    // Returns the real (non-virtual, non-duplicate) printers installed on this computer.
    // Blocking call: it can take a moment with network printers, so call it from a
    // background thread (Task.Run), not directly from Update().
    public static List<Scene1Backend.PrinterInfo> GetPrinters()
    {
        List<Scene1Backend.PrinterInfo> Result = new List<Scene1Backend.PrinterInfo>();

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        string DefaultPrinter = GetDefaultPrinterName();

        HashSet<string> SeenPrinters = new HashSet<string>();

        foreach (RawPrinter Raw in EnumeratePrinters())
        {
            if (string.IsNullOrEmpty(Raw.Name))
                continue;

            if (IsVirtualPrinter(Raw.Name))
                continue;

            string DuplicateKey = CopySuffix.Replace(Raw.Name, "").ToLowerInvariant();

            if (!SeenPrinters.Add(DuplicateKey))
                continue;

            Scene1Backend.PrinterInfo Info = new Scene1Backend.PrinterInfo();

            Info.name = Raw.Name;
            Info.status = StatusToText(Raw.Status);
            Info.isDefault = string.Equals(Raw.Name, DefaultPrinter, StringComparison.OrdinalIgnoreCase);

            Info.driverName = Raw.DriverName ?? "";
            Info.portName = Raw.PortName ?? "";

            int Ppm = GetCapability(Raw.Name, Raw.PortName, DC_PRINTRATEPPM);
            Info.PPM = Ppm > 0 ? Ppm : 0;

            Info.supportsColorPrinting = GetCapability(Raw.Name, Raw.PortName, DC_COLORDEVICE) > 0;
            Info.supportsDoubleSidedPrinting = GetCapability(Raw.Name, Raw.PortName, DC_DUPLEX) > 0;

            Result.Add(Info);
        }
#endif

        return Result;
    }


    static bool IsVirtualPrinter(string Name)
    {
        string Lower = Name.ToLowerInvariant();

        foreach (string Keyword in VirtualPrinterKeywords)
        {
            if (Lower.Contains(Keyword.ToLowerInvariant()))
                return true;
        }

        return false;
    }


#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN

    class RawPrinter
    {
        public string Name;
        public string PortName;
        public string DriverName;
        public uint Status;
    }


    // ---------- Win32 declarations ----------

    const uint PRINTER_ENUM_LOCAL = 0x00000002;
    const uint PRINTER_ENUM_CONNECTIONS = 0x00000004;

    const ushort DC_DUPLEX = 7;
    const ushort DC_PRINTRATEPPM = 31;
    const ushort DC_COLORDEVICE = 32;

    // PRINTER_INFO_2. Pointer fields we don't need are IntPtr.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PRINTER_INFO_2
    {
        public string pServerName;
        public string pPrinterName;
        public string pShareName;
        public string pPortName;
        public string pDriverName;
        public string pComment;
        public string pLocation;
        public IntPtr pDevMode;
        public string pSepFile;
        public string pPrintProcessor;
        public string pDatatype;
        public string pParameters;
        public IntPtr pSecurityDescriptor;
        public uint Attributes;
        public uint Priority;
        public uint DefaultPriority;
        public uint StartTime;
        public uint UntilTime;
        public uint Status;
        public uint cJobs;
        public uint AveragePPM;
    }

    [DllImport("winspool.drv", EntryPoint = "EnumPrintersW", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool EnumPrinters(
        uint Flags,
        string Name,
        uint Level,
        IntPtr pPrinterEnum,
        uint cbBuf,
        out uint pcbNeeded,
        out uint pcReturned);

    [DllImport("winspool.drv", EntryPoint = "GetDefaultPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool GetDefaultPrinter(StringBuilder pszBuffer, ref uint pcchBuffer);

    [DllImport("winspool.drv", EntryPoint = "DeviceCapabilitiesW", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern int DeviceCapabilities(
        string pDevice,
        string pPort,
        ushort fwCapability,
        IntPtr pOutput,
        IntPtr pDevMode);


    // ---------- Helpers ----------

    static List<RawPrinter> EnumeratePrinters()
    {
        List<RawPrinter> Printers = new List<RawPrinter>();

        uint Flags = PRINTER_ENUM_LOCAL | PRINTER_ENUM_CONNECTIONS;

        // First call only asks how big the buffer must be.
        EnumPrinters(Flags, null, 2, IntPtr.Zero, 0, out uint Needed, out uint Returned);

        if (Needed == 0)
            return Printers;

        IntPtr Buffer = Marshal.AllocHGlobal((int)Needed);

        try
        {
            if (!EnumPrinters(Flags, null, 2, Buffer, Needed, out Needed, out Returned))
                return Printers;

            int StructSize = Marshal.SizeOf(typeof(PRINTER_INFO_2));

            for (int i = 0; i < Returned; i++)
            {
                IntPtr Item = new IntPtr(Buffer.ToInt64() + (long)i * StructSize);

                PRINTER_INFO_2 Info = (PRINTER_INFO_2)Marshal.PtrToStructure(Item, typeof(PRINTER_INFO_2));

                Printers.Add(new RawPrinter
                {
                    Name = Info.pPrinterName,
                    PortName = Info.pPortName,
                    DriverName = Info.pDriverName,
                    Status = Info.Status
                });
            }
        }
        finally
        {
            Marshal.FreeHGlobal(Buffer);
        }

        return Printers;
    }


    static string GetDefaultPrinterName()
    {
        uint Length = 0;

        GetDefaultPrinter(null, ref Length);

        if (Length == 0)
            return "";

        StringBuilder Name = new StringBuilder((int)Length);

        return GetDefaultPrinter(Name, ref Length) ? Name.ToString() : "";
    }


    // Same call the old Node route made. Returns -1 if the driver can't answer.
    static int GetCapability(string PrinterName, string PortName, ushort Capability)
    {
        try
        {
            return DeviceCapabilities(PrinterName, PortName, Capability, IntPtr.Zero, IntPtr.Zero);
        }
        catch (Exception)
        {
            return -1;
        }
    }


    // Turns the spooler's status flags into the same kind of word the old route returned
    // ("Normal", "Offline", ...). If several flags are set, the most important one wins.
    static string StatusToText(uint Status)
    {
        if (Status == 0) return "Normal";

        if ((Status & 0x00000080) != 0) return "Offline";
        if ((Status & 0x00001000) != 0) return "NotAvailable";
        if ((Status & 0x00000002) != 0) return "Error";
        if ((Status & 0x00000008) != 0) return "PaperJam";
        if ((Status & 0x00000010) != 0) return "PaperOut";
        if ((Status & 0x00000040) != 0) return "PaperProblem";
        if ((Status & 0x00400000) != 0) return "DoorOpen";
        if ((Status & 0x00040000) != 0) return "NoToner";
        if ((Status & 0x00020000) != 0) return "TonerLow";
        if ((Status & 0x00100000) != 0) return "UserIntervention";
        if ((Status & 0x00000001) != 0) return "Paused";
        if ((Status & 0x00000400) != 0) return "Printing";
        if ((Status & 0x00000200) != 0) return "Busy";

        return "Other";
    }

#endif
}