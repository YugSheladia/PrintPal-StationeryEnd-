using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;


//Prints a PDF straight to a Windows printer: PDFium ( the same PDF engine Chrome and Edge use ) draws every page onto the
//printer's GDI device context, so no other program ( SumatraPDF ) has to be started.
//
//TryPrint / TryPrintHeader return FALSE when this class did not handle the job ( the settings are not supported here,
//or pdfium.dll could not be loaded ), and then the caller falls back to SumatraPDF - nothing was sent to the printer.
//They return TRUE when the job was handled, and Result then says if it was submitted or if it failed.
//
//Must be called from a background thread ( it is called from WindowsPrinter, which already runs on Task.Run ).
public static class PdfiumPrinter
{
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN

    //Set to false to always use SumatraPDF.
    public static bool Enabled = true;

    //Paper size sent to the driver ( DMPAPER_A4 ).
    private const short PaperA4 = 9;


    //------------------------------------------------------------------
    // PDFium
    //------------------------------------------------------------------

    private const string PdfiumDll = "pdfium";

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void FPDF_InitLibrary();

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr FPDF_LoadMemDocument(IntPtr DataBuffer, int Size, IntPtr Password);

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern int FPDF_GetPageCount(IntPtr Document);

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr FPDF_LoadPage(IntPtr Document, int PageIndex);

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern double FPDF_GetPageWidth(IntPtr Page);

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern double FPDF_GetPageHeight(IntPtr Page);

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void FPDF_RenderPage(IntPtr DC, IntPtr Page, int StartX, int StartY, int SizeX, int SizeY, int Rotate, int Flags);

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void FPDF_ClosePage(IntPtr Page);

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void FPDF_CloseDocument(IntPtr Document);

    [DllImport(PdfiumDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern uint FPDF_GetLastError();

    private const int FPDF_ANNOT = 0x01;
    private const int FPDF_GRAYSCALE = 0x08;
    private const int FPDF_PRINTING = 0x800;


    //------------------------------------------------------------------
    // Windows ( spooler + GDI )
    //------------------------------------------------------------------

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool OpenPrinter(string PrinterName, out IntPtr Printer, IntPtr Defaults);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr Printer);

    [DllImport("winspool.drv", EntryPoint = "DocumentPropertiesW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int DocumentProperties(IntPtr Window, IntPtr Printer, string DeviceName, IntPtr Output, IntPtr Input, int Mode);

    [DllImport("gdi32.dll", EntryPoint = "CreateDCW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateDC(string Driver, string Device, string Output, IntPtr DevMode);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr DC);

    [DllImport("gdi32.dll")]
    private static extern int GetDeviceCaps(IntPtr DC, int Index);

    [DllImport("gdi32.dll", EntryPoint = "StartDocW", SetLastError = true)]
    private static extern int StartDoc(IntPtr DC, IntPtr DocInfo);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern int EndDoc(IntPtr DC);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern int AbortDoc(IntPtr DC);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern int StartPage(IntPtr DC);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern int EndPage(IntPtr DC);

    private const int HORZRES = 8;
    private const int VERTRES = 10;
    private const int LOGPIXELSX = 88;
    private const int LOGPIXELSY = 90;

    private const int DM_IN_BUFFER = 8;
    private const int DM_OUT_BUFFER = 2;

    private const int DM_COPIES = 0x100;
    private const int DM_PAPERSIZE = 0x2;
    private const int DM_COLOR = 0x800;
    private const int DM_DUPLEX = 0x1000;
    private const int DM_COLLATE = 0x8000;

    //Byte offsets inside DEVMODEW.
    private const int OffsetFields = 72;
    private const int OffsetPaperSize = 78;
    private const int OffsetCopies = 86;
    private const int OffsetColor = 92;
    private const int OffsetDuplex = 94;
    private const int OffsetCollate = 100;


    //PDFium is not thread safe, and two printers can be printing at the same time - so the drawing is done one job at a time.
    private static readonly object PdfiumLock = new object();

    private static bool LibraryInitialised;
    private static bool LibraryBroken;


    private class Settings
    {
        public string PDFPath;
        public string PrinterName;
        public string DocumentName;

        public int FirstPage = 1;   //1-based, inclusive
        public int LastPage = 0;    //0 = up to the last page
        public int PageFilter = 0;  //0 = all, 1 = odd pages only, 2 = even pages only

        public int Copies = 1;
        public bool Collate;
        public bool Duplex;
        public bool Mono;
    }



    //------------------------------------------------------------------
    // Entry points
    //------------------------------------------------------------------

    //The document ( or its merged PDF ). CopiesAreInPDF = the copies are already inside the PDF ( see SumatraArguments ).
    public static bool TryPrint
    (
        PrintDocument Document,
        Printer Printer,
        string PDFPath,
        bool CopiesAreInPDF,
        out PrintResult Result
    )
    {
        Result = null;

        if (!Enabled || LibraryBroken)
            return false;

        PrintDetails Print = Document.Print;


        //Not supported here ( SumatraPDF is used for these, as before ).
        if (Print.Orientation == OrientationEnum.Landscape)
            return false;

        switch (Print.PagesPerSheet)
        {
            case PagesPerSheetEnum._2:
            case PagesPerSheetEnum._4:
            case PagesPerSheetEnum._8:
            case PagesPerSheetEnum._16:
                return false;
        }


        Settings Job = new Settings();

        Job.PDFPath = PDFPath;
        Job.PrinterName = Printer.Name;
        Job.DocumentName = Path.GetFileName(PDFPath);

        if (Document.HasPageRange && !CopiesAreInPDF)
        {
            Job.FirstPage = Document.FirstPage;
            Job.LastPage = Document.LastPage;
        }

        if (!CopiesAreInPDF)
        {
            Job.Copies = Math.Max(1, Document.EffectiveCopies);

            Job.Collate =
                Print.CollatedOrNot == CollatedOrNotEnum.Collated;
        }

        Job.Duplex = Print.SideSelection == SideSelectionEnum.DoubleSided;
        Job.Mono = Print.Color == ColorEnum.BlackAndWhite;

        if (Print.PageSelection == PageSelectionEnum.OddPages)
            Job.PageFilter = 1;
        else if (Print.PageSelection == PageSelectionEnum.EvenPages)
            Job.PageFilter = 2;

        return Run(Job, out Result);
    }



    //The separate header page: black and white, single sided, one copy.
    public static bool TryPrintHeader
    (
        string HeaderPDFPath,
        Printer Printer,
        out PrintResult Result
    )
    {
        Result = null;

        if (!Enabled || LibraryBroken)
            return false;

        Settings Job = new Settings();

        Job.PDFPath = HeaderPDFPath;
        Job.PrinterName = Printer.Name;
        Job.DocumentName = Path.GetFileName(HeaderPDFPath);
        Job.Mono = true;

        return Run(Job, out Result);
    }



    //------------------------------------------------------------------
    // The printing itself
    //------------------------------------------------------------------

    private static bool Run(Settings Job, out PrintResult Result)
    {
        Result = new PrintResult();

        if (IntPtr.Size != 8)
            return false;

        Stopwatch Timer = Stopwatch.StartNew();

        lock (PdfiumLock)
        {
            IntPtr DataBuffer = IntPtr.Zero;
            IntPtr Document = IntPtr.Zero;
            IntPtr DC = IntPtr.Zero;
            IntPtr DevMode = IntPtr.Zero;
            IntPtr DocInfo = IntPtr.Zero;
            IntPtr NamePointer = IntPtr.Zero;

            bool DocStarted = false;

            try
            {
                //--- 1. Load PDFium and the PDF. Nothing has been sent to the printer yet, so a failure here means 'not handled'.
                try
                {
                    if (!LibraryInitialised)
                    {
                        FPDF_InitLibrary();
                        LibraryInitialised = true;
                    }

                    byte[] Bytes = File.ReadAllBytes(Job.PDFPath);

                    DataBuffer = Marshal.AllocHGlobal(Bytes.Length);
                    Marshal.Copy(Bytes, 0, DataBuffer, Bytes.Length);

                    Document = FPDF_LoadMemDocument(DataBuffer, Bytes.Length, IntPtr.Zero);
                }
                catch (DllNotFoundException Missing)
                {
                    LibraryBroken = true;

                    UnityEngine.Debug.LogWarning
                    (
                        "pdfium.dll could not be loaded, using SumatraPDF instead. " +
                        "( Put pdfium.dll in Assets/Plugins/x86_64 ) " + Missing.Message
                    );

                    return false;
                }
                catch (EntryPointNotFoundException WrongDll)
                {
                    LibraryBroken = true;

                    UnityEngine.Debug.LogWarning
                    (
                        "pdfium.dll is not the expected build, using SumatraPDF instead. " + WrongDll.Message
                    );

                    return false;
                }
                catch (BadImageFormatException WrongBits)
                {
                    LibraryBroken = true;

                    UnityEngine.Debug.LogWarning
                    (
                        "pdfium.dll is not a 64-bit build, using SumatraPDF instead. " + WrongBits.Message
                    );

                    return false;
                }

                if (Document == IntPtr.Zero)
                {
                    //PDFium can't open this file. Let SumatraPDF have a go.
                    UnityEngine.Debug.LogWarning
                    (
                        $"PDFium could not open '{Job.DocumentName}' ( error {FPDF_GetLastError()} ), using SumatraPDF instead."
                    );

                    return false;
                }


                //--- 2. Which pages ( and in which order ).
                int PageCount = FPDF_GetPageCount(Document);

                int First = Math.Max(1, Job.FirstPage);
                int Last = Job.LastPage <= 0 ? PageCount : Math.Min(Job.LastPage, PageCount);

                List<int> Pages = new List<int>();

                for (int Page = First; Page <= Last; Page++)
                {
                    if (Job.PageFilter == 1 && Page % 2 == 0) continue;
                    if (Job.PageFilter == 2 && Page % 2 == 1) continue;

                    Pages.Add(Page - 1);
                }

                if (Pages.Count == 0)
                {
                    Result.Success = false;
                    Result.Message = "There are no pages to print ( check the page range ).";
                    return true;
                }

                List<int> Sequence = new List<int>();

                if (Job.Collate)
                {
                    for (int Copy = 0; Copy < Job.Copies; Copy++)
                        Sequence.AddRange(Pages);
                }
                else
                {
                    foreach (int Page in Pages)
                        for (int Copy = 0; Copy < Job.Copies; Copy++)
                            Sequence.Add(Page);
                }


                //--- 3. The printer's settings.
                DevMode = BuildDevMode(Job);

                DC = CreateDC("WINSPOOL", Job.PrinterName, null, DevMode);

                if (DC == IntPtr.Zero)
                {
                    Result.Success = false;
                    Result.Message = $"Could not open printer '{Job.PrinterName}' ( Windows error {Marshal.GetLastWin32Error()} ).";
                    return true;
                }

                int AreaWidth = GetDeviceCaps(DC, HORZRES);
                int AreaHeight = GetDeviceCaps(DC, VERTRES);
                int DpiX = GetDeviceCaps(DC, LOGPIXELSX);
                int DpiY = GetDeviceCaps(DC, LOGPIXELSY);

                if (AreaWidth <= 0 || AreaHeight <= 0 || DpiX <= 0 || DpiY <= 0)
                {
                    Result.Success = false;
                    Result.Message = "The printer did not report its page size.";
                    return true;
                }


                //--- 4. StartDoc. The document name is the PDF's file name, so PrintMonitor can find the job in the spooler.
                NamePointer = Marshal.StringToHGlobalUni(Job.DocumentName);

                //DOCINFOW ( 64-bit ): cbSize @0, lpszDocName @8, lpszOutput @16, lpszDatatype @24, fwType @32.
                DocInfo = Marshal.AllocHGlobal(40);

                for (int Offset = 0; Offset < 40; Offset += 8)
                    Marshal.WriteInt64(DocInfo, Offset, 0);

                Marshal.WriteInt32(DocInfo, 0, 40);
                Marshal.WriteIntPtr(DocInfo, 8, NamePointer);

                if (StartDoc(DC, DocInfo) <= 0)
                {
                    Result.Success = false;
                    Result.Message = $"Windows refused the print job ( error {Marshal.GetLastWin32Error()} ).";
                    return true;
                }

                DocStarted = true;

                int Flags = FPDF_ANNOT | FPDF_PRINTING;

                if (Job.Mono)
                    Flags |= FPDF_GRAYSCALE;


                //--- 5. Draw every page.
                foreach (int PageIndex in Sequence)
                {
                    IntPtr Page = FPDF_LoadPage(Document, PageIndex);

                    if (Page == IntPtr.Zero)
                        throw new Exception($"PDFium could not read page {PageIndex + 1}.");

                    try
                    {
                        double WidthPoints = FPDF_GetPageWidth(Page);
                        double HeightPoints = FPDF_GetPageHeight(Page);

                        double WidthPixels = WidthPoints / 72.0 * DpiX;
                        double HeightPixels = HeightPoints / 72.0 * DpiY;

                        //A landscape page on portrait paper is turned, so it is not shrunk into a tiny strip.
                        int Rotate = 0;

                        if (WidthPoints > HeightPoints && AreaHeight >= AreaWidth)
                        {
                            Rotate = 1;

                            double Swap = WidthPixels;
                            WidthPixels = HeightPixels;
                            HeightPixels = Swap;
                        }

                        //Shrink to fit if it is bigger than the printable area ( never enlarged ), and centre it.
                        double Scale = Math.Min(1.0, Math.Min(AreaWidth / WidthPixels, AreaHeight / HeightPixels));

                        int DrawWidth = (int)Math.Round(WidthPixels * Scale);
                        int DrawHeight = (int)Math.Round(HeightPixels * Scale);

                        int StartX = (AreaWidth - DrawWidth) / 2;
                        int StartY = (AreaHeight - DrawHeight) / 2;

                        if (StartPage(DC) <= 0)
                            throw new Exception($"StartPage failed ( error {Marshal.GetLastWin32Error()} ).");

                        FPDF_RenderPage(DC, Page, StartX, StartY, DrawWidth, DrawHeight, Rotate, Flags);

                        if (EndPage(DC) <= 0)
                            throw new Exception($"EndPage failed ( error {Marshal.GetLastWin32Error()} ).");
                    }
                    finally
                    {
                        FPDF_ClosePage(Page);
                    }
                }


                if (EndDoc(DC) <= 0)
                {
                    DocStarted = false;

                    Result.Success = false;
                    Result.Message = $"Windows could not finish the print job ( error {Marshal.GetLastWin32Error()} ).";
                    return true;
                }

                DocStarted = false;

                UnityEngine.Debug.Log
                (
                    $"[{Job.PrinterName}] PDFium sent '{Job.DocumentName}' to the spooler: " +
                    $"{Sequence.Count} page(s) in {Timer.ElapsedMilliseconds} ms."
                );

                Result.Success = true;
                Result.Message = "Submitted successfully.";
                return true;
            }
            catch (Exception Exception)
            {
                if (DocStarted && DC != IntPtr.Zero)
                {
                    try { AbortDoc(DC); } catch { }
                }

                Result.Success = false;
                Result.Message = "Print failed: " + Exception.Message;
                Result.Exception = Exception;

                return true;
            }
            finally
            {
                if (DC != IntPtr.Zero) DeleteDC(DC);
                if (Document != IntPtr.Zero) FPDF_CloseDocument(Document);
                if (DataBuffer != IntPtr.Zero) Marshal.FreeHGlobal(DataBuffer);
                if (DevMode != IntPtr.Zero) Marshal.FreeHGlobal(DevMode);
                if (DocInfo != IntPtr.Zero) Marshal.FreeHGlobal(DocInfo);
                if (NamePointer != IntPtr.Zero) Marshal.FreeHGlobal(NamePointer);
            }
        }
    }



    //The printer's default DEVMODE with our settings applied. The caller frees it.
    //Copies are always 1 here - they are done by drawing the pages again ( see Run ).
    private static IntPtr BuildDevMode(Settings Job)
    {
        IntPtr Printer;

        if (!OpenPrinter(Job.PrinterName, out Printer, IntPtr.Zero))
            throw new Exception($"Could not open printer '{Job.PrinterName}' ( error {Marshal.GetLastWin32Error()} ).");

        try
        {
            int Size = DocumentProperties(IntPtr.Zero, Printer, Job.PrinterName, IntPtr.Zero, IntPtr.Zero, 0);

            if (Size <= 0)
                throw new Exception("The printer driver did not return its settings.");

            IntPtr DevMode = Marshal.AllocHGlobal(Size);

            try
            {
                for (int Offset = 0; Offset < Size; Offset++)
                    Marshal.WriteByte(DevMode, Offset, 0);

                //The driver's defaults.
                if (DocumentProperties(IntPtr.Zero, Printer, Job.PrinterName, DevMode, IntPtr.Zero, DM_OUT_BUFFER) != 1)
                    throw new Exception("The printer driver would not give its default settings.");

                int Fields = Marshal.ReadInt32(DevMode, OffsetFields);

                Fields |= DM_COPIES | DM_PAPERSIZE | DM_COLOR | DM_DUPLEX | DM_COLLATE;

                Marshal.WriteInt32(DevMode, OffsetFields, Fields);

                Marshal.WriteInt16(DevMode, OffsetPaperSize, PaperA4);
                Marshal.WriteInt16(DevMode, OffsetCopies, 1);
                Marshal.WriteInt16(DevMode, OffsetColor, (short)(Job.Mono ? 1 : 2));
                Marshal.WriteInt16(DevMode, OffsetDuplex, (short)(Job.Duplex ? 2 : 1));   //2 = long edge
                Marshal.WriteInt16(DevMode, OffsetCollate, 0);

                //Let the driver check ( and correct ) what was asked for.
                if (DocumentProperties(IntPtr.Zero, Printer, Job.PrinterName, DevMode, DevMode, DM_IN_BUFFER | DM_OUT_BUFFER) != 1)
                    throw new Exception("The printer driver did not accept the print settings.");

                return DevMode;
            }
            catch
            {
                Marshal.FreeHGlobal(DevMode);
                throw;
            }
        }
        finally
        {
            ClosePrinter(Printer);
        }
    }

#else

    //Not Windows: nothing is handled here.
    public static bool Enabled = false;

    public static bool TryPrint(PrintDocument Document, Printer Printer, string PDFPath, bool CopiesAreInPDF, out PrintResult Result)
    {
        Result = null;
        return false;
    }

    public static bool TryPrintHeader(string HeaderPDFPath, Printer Printer, out PrintResult Result)
    {
        Result = null;
        return false;
    }

#endif
}