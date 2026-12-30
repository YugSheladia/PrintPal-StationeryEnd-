//namespaces =
using System;
using System.Collections.Generic;
using UnityEngine;





public class PrintManager : MonoBehaviour
{
    //Script references
    [SerializeField] public Scene2Manager Scene2ManagerScript;
    [SerializeField] Scene2Backend Scene2BackendScript;
    [SerializeField] HomePage HomePageScript;
    [SerializeField] public QueueManager QueueManagerScript;





    //This is the reference to the only instance of PrintManager =
    public static PrintManager Instance;






    private PrintJob LastFailedJob;





    //A list of all Printers =
    public List<PrinterWorker> Workers = new List<PrinterWorker>();

    //Flat time ( in seconds ) added ONCE to every order's estimate, to make up for any additional delay
    //( spooler, printer warm-up etc. ). It used to be added to every single document, which made orders with
    //many documents far slower than they needed to be.
    const float PaddingSeconds_PerOrder = 30f;

    //Index used to break ties between printers which are equally loaded ( the printer after the last one used goes first ).
    int NextWorkerIndex = 0;





    //The most sheets ONE batch may use, header sheet included. It is also what decides how an order is printed =
    //
    //Case 1 = the whole order is <= SheetLimit sheets          -> the whole order goes to ONE printer ( like before ).
    //Case 2 = the order is bigger, but every print is <= limit  -> the prints are spread between the printers.
    //Case 3 = the order is bigger, and some print is > limit     -> same, and the big prints are cut into batches
    //                                                              ( all batches of a print stay on the same printer ).
    //
    //A constant for now. Later it will come from the Stationery table ( a batch size column, default 100 ).
    public const int SheetLimit = 100;



    //Progress of an order which is split into parts ( one PrintJob per printer ).
    //An order is only completed once EVERY part has been printed.
    private class OrderProgress
    {
        //The PrintJobs ( parts ) of this order.
        public List<PrintJob> Parts = new List<PrintJob>();

        public int PartsFinished = 0;

        //True once some part could not be printed anywhere. The order has then been marked as Failed.
        public bool Failed = false;

        //False while the parts are still being queued ( so no time is reported for an order which is half queued ).
        public bool AllPartsQueued = false;

        //The whole-minute number which was last sent to the backend ( int.MinValue = nothing sent yet ).
        public int LastReportedMinutes = int.MinValue;
    }

    private readonly Dictionary<int, OrderProgress> OrderProgressByID = new Dictionary<int, OrderProgress>();







    //This HashSet contains all orders which are processing, so an order doesn't arrive in the same queue again,
    //or 2 workers dont have the same order at the same time.

    private readonly HashSet<int> ProcessingOrders = new();



    //To add the said Order in ProcessingOrders HashSet.
    public void BeginProcessingOrder(int OrderID)
    {
        //Debug.Log("Starting the processing of Order ID = " + OrderID);
        ProcessingOrders.Add(OrderID);
    }

    //To remove the said Order from ProcessingOrders HashSet.
    public void EndProcessingOrder(int OrderID)
    {
        //Debug.Log("Ended the processing of Order ID = " + OrderID);
        ProcessingOrders.Remove(OrderID);
    }






    //To check if =
    //a. ProcessingOrders HashSet contains the said Order.
    //OR
    //b. Any worker has the said Order.
    public bool IsOrderAlreadyHandled(int OrderID)
    {
        return
                IsOrderBeingProcessed(OrderID)
                ||
                AnyWorkerHasOrder(OrderID);
    }

    //To check if the ProcessingOrders HashSet contains the said Order or not.
    public bool IsOrderBeingProcessed(int OrderID)
    {
        return ProcessingOrders.Contains(OrderID);
    }

    //To check if any worker has the said Order.
    public bool AnyWorkerHasOrder(int OrderID)
    {
        foreach (PrinterWorker Worker in Workers)
        {
            if (Worker.Queue.ContainsOrder(OrderID))
            {
                return true;
            }
        }

        return false;
    }





    //To check if the HashSet has any orders in it currently.
    public bool Is_ProcessingOrders_HashSet_Empty()
    {
        if (ProcessingOrders.Count <= 0)
        {
            return true;
        }

        return false;
    }





    //To remove all Orders from ProcessingOrders HashSet.
    public void EmptyProcessingOrdersHashSet()
    {
        ProcessingOrders.Clear();
    }











    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        RefreshWorkersFromApprovedPrinters();
    }

    // Rebuilds the worker list from Script1.SelectedPrinters (the selected
    // printer list fetched at login via Scene1Backend/Settings_Backend's
    // GetApprovedPrintersFromServer).

    // Call this again from those scripts
    // right after Script1.SetPrinters(...) if PrintManager is a persistent
    // singleton that might Start() before login finishes, or whenever the
    // stationery's approved-printer list changes mid-session.
    public void RefreshWorkersFromApprovedPrinters()
    {
        //-------------------------------------------------------------------
        // Preserve the current working/non-working state.
        //
        // This is important because RefreshWorkersFromApprovedPrinters()
        // should NOT automatically JumpStart a printer that 
        // the operator intentionally disabled.
        //
        // In simple language, we are making a dictionary, in which the
        // the keys will represent the Printers / Workers, and their 
        // respective values will represent their working state.
        //-------------------------------------------------------------------

        Dictionary<string, bool> PreviousWorkingStates = new Dictionary<string, bool>();

        foreach (PrinterWorker ExistingWorker in Workers)
        {
            if (ExistingWorker == null || ExistingWorker.Printer == null)
            {
                continue;
            }

            string Key = ExistingWorker.Printer.Name;

            if (!string.IsNullOrEmpty(Key))
            {
                PreviousWorkingStates[Key] = ExistingWorker.WorkedLastTime;
            }
        }


        //-----------------------------------------------------
        // Rebuild workers using the dictionary formed above.
        //-----------------------------------------------------

        Workers.Clear();

        NextWorkerIndex = 0;


        foreach (Printer P in Script1.SelectedPrinters)
        {
            if (!P.IsSelected)
            {
                continue;
            }


            //--------------------------------------------------
            // Create worker.
            //--------------------------------------------------

            PrinterWorker Worker =
                new PrinterWorker
                (
                    this,
                    Scene2BackendScript,
                    P
                );



            //--------------------------------------------------
            // Restore previous manual/failure state.
            //
            // New printers default to working.
            //--------------------------------------------------

            string Key = P.Name;

            if
            (
                !string.IsNullOrEmpty(Key)
                &&
                PreviousWorkingStates.TryGetValue
                (
                    Key,
                    out bool PreviousState
                )
            )
            {
                Worker.WorkedLastTime = PreviousState;

                Worker.Printer.IsOnline = PreviousState;
            }
            else
            {
                Worker.WorkedLastTime = true;
            }

            Workers.Add(Worker);
        }


        //--------------------------------------------------
        // Reset round-robin position.
        //--------------------------------------------------

        NextWorkerIndex = 0;


        if (Workers.Count == 0)
        {
            Debug.LogWarning
            (
                "No approved/selected printers found for this stationery."
            );
        }

        Debug.Log("Updated the Workers list in PrintManager.");
    }










    //This function is used to create a PrintJob.

    //=============================================================================================================================================
    //A user clicks on 'Print' button in OrderStatus panel ->
    //OrderStatus.ClickedPrintButton() -> Scene2Backend.ProcessOrder() -> ValidateOrder() + DownloadPDFs() + CreatePrintJob() + QueuePrintJob().
    //=============================================================================================================================================

    public PrintJob CreatePrintJob(OrderSummary Order)
    {
        PrintJob Job = new PrintJob();

        Job.OrderID = Order.OrderID;
        Job.UserID = Order.UserID;
        Job.Username = Order.Username;

        Job.Status = PrintJobStatus.Waiting;
        Job.StatusMessage = "Waiting...";






        foreach (PrintDetails Print in Order.Prints)
        {
            if (string.IsNullOrEmpty(Print.LocalPDFPath))
            {
                Debug.LogError
                (
                    $"Print {Print.PrintID} has no downloaded PDF."
                );

                Scene2ManagerScript.MessageText.text =
                    "An OrderID = " + Order.OrderID + "'s print's PDF could not be found. " +
                    "Check the downloads folder, or ask the user to send the Order again.";

                Scene2ManagerScript.EnableMessagePanel();

                return null;
            }

            PrintDocument Document = new PrintDocument(Print);

            Job.Documents.Add(Document);
        }






        // Note: Job.Printer isn't set here anymore - it gets assigned once
        // QueuePrintJob picks which worker/printer will handle it.

        return Job;
    }








    //============================================================================
    //QueuePrintJob -> PlanAndQueue_Whole() / PlanAndQueue_Split()
    //
    //The PrintJob which arrives here ( from CreatePrintJob() ) holds ALL prints of the order, each as ONE PrintDocument.
    //From here it is either given to one printer as it is ( case 1 ), or it is cut into 'parts' =
    //one new PrintJob for each printer, which holds that printer's prints / batches ( cases 2 and 3 ).
    //============================================================================
    public bool QueuePrintJob(PrintJob Job)
    {
        if (Job == null)
        {
            Debug.LogError
            (
                "Cannot queue a null PrintJob."
            );

            return false;
        }


        if (Workers.Count == 0)
        {
            Debug.LogWarning("0 printers available.");

            Scene2ManagerScript.MessageText.text =
                "0 printers connected\n" +
                "Go to settings and connect a printer to begin printing.";

            Scene2ManagerScript.EnableMessagePanel();

            Job.Status = PrintJobStatus.Failed;

            Job.StatusMessage = "No compatible printer available.";

            return false;
        }


        //--------------------------------------------------
        // "Print x of y" on the headers.
        //--------------------------------------------------

        for (int i = 0; i < Job.Documents.Count; i++)
        {
            Job.Documents[i].PrintOrdinal = i + 1;
            Job.Documents[i].PrintsInOrder = Job.Documents.Count;
        }


        //--------------------------------------------------
        // Total sheets of the order ( each print also has 1 header sheet ).
        //--------------------------------------------------

        int OrderSheets = 0;

        foreach (PrintDocument Document in Job.Documents)
        {
            OrderSheets += Document.ContentSheets + 1;
        }


        bool Queued;

        if (OrderSheets <= SheetLimit)
        {
            Queued = PlanAndQueue_Whole(Job, OrderSheets);
        }
        else
        {
            Queued = PlanAndQueue_Split(Job);
        }


        if (!Queued)
        {
            Job.Status = PrintJobStatus.Failed;

            Job.StatusMessage = "No compatible printer available.";

            Scene2ManagerScript.MessageText.text =
                "Order of ID = " + Job.OrderID + " could not be printed." +
                " This usually happens when no selected printer supports Duplex / Color Printing, or has insufficient number of pages left in tray.";

            Scene2ManagerScript.EnableMessagePanel();

            return false;
        }


        QueueManagerScript.RefreshQueuedOrders();

        return true;
    }


    //Case 1 : the whole order goes to the printer which will be free the earliest.
    private bool PlanAndQueue_Whole(PrintJob Job, int OrderSheets)
    {
        //Prints which the backend says are already printed ( the app was closed in the middle of this order ) are skipped.
        foreach (PrintDocument Document in Job.Documents)
        {
            Document.BatchNumber = 1;
            Document.TotalBatches = 1;

            ApplySavedBatch(Job, Document);
        }

        Job.Documents.RemoveAll(Document => Document.Status == PrintDocumentStatus.Completed);

        if (Job.Documents.Count == 0)
        {
            return CompleteWithoutPrinting(Job);
        }

        PrinterWorker Worker =
            PickWorkerByLoad
            (
                OrderNeedsColor(Job),
                OrderNeedsDuplex(Job),
                PaperNeededForJob(Job),
                SheetsOfJob(Job),
                null,
                null,
                null,
                null
            );

        if (Worker == null)
        {
            return false;
        }

        Job.PartNumber = 1;
        Job.TotalParts = 1;

        OrderProgress Progress = new OrderProgress();
        Progress.Parts.Add(Job);
        OrderProgressByID[Job.OrderID] = Progress;

        Worker.Enqueue(Job);

        Progress.AllPartsQueued = true;

        ReportOrderTimes();

        return true;
    }


    //One print of the order ( with all its batches ), which is going to ONE printer.
    private class PrintUnit
    {
        public List<PrintDocument> Batches = new List<PrintDocument>();

        //All sheets of the unit ( header sheets included ), used for the time.
        public int Sheets;

        //Sheets which must be in the tray when the unit starts ( the first batch only, the tray is refilled for the others ).
        public int FirstBatchSheets;

        //False if every batch of this print was already printed.
        public bool HasPending;

        public bool NeedsColor;
        public bool NeedsDuplex;

        public PrinterWorker Worker;
    }


    //Cases 2 and 3 : the prints are spread between the printers.
    private bool PlanAndQueue_Split(PrintJob Job)
    {
        //--------------------------------------------------
        // STEP 1: Cut every print into batches ( usually just 1 ).
        //--------------------------------------------------

        List<PrintUnit> Units = new List<PrintUnit>();

        foreach (PrintDocument Original in Job.Documents)
        {
            PrintUnit Unit = new PrintUnit();

            List<PrintPlanner.PlannedBatch> Planned = PrintPlanner.PlanBatches(Original.Print, SheetLimit);

            foreach (PrintPlanner.PlannedBatch Batch in Planned)
            {
                PrintDocument Document = new PrintDocument(Original.Print);

                Document.PrintOrdinal = Original.PrintOrdinal;
                Document.PrintsInOrder = Original.PrintsInOrder;

                Document.BatchNumber = Batch.BatchNumber;
                Document.TotalBatches = Planned.Count;

                Document.PageStart = Batch.PageStart;
                Document.PageEnd = Batch.PageEnd;

                Document.CopyFrom = Batch.CopyFrom;
                Document.CopyTo = Batch.CopyTo;
                Document.BatchCopies = Batch.Copies;

                Document.BatchSheets = Batch.Sheets;

                //Batches which the backend says are already printed are skipped.
                ApplySavedBatch(Job, Document);

                if (Batch.Sheets + 1 > SheetLimit)
                {
                    Debug.LogWarning
                    (
                        $"Print {Original.Print.PrintID} ( batch {Batch.BatchNumber} ) needs {Batch.Sheets + 1} sheets, " +
                        $"which is over the limit of {SheetLimit}, but its pages can't be cut ( odd / even pages or more than 1 page per sheet )."
                    );
                }

                Unit.Batches.Add(Document);

                if (Document.Status != PrintDocumentStatus.Completed)
                {
                    Unit.Sheets += Batch.Sheets + 1;
                }
            }

            PrintDocument FirstPending = null;

            foreach (PrintDocument Batch in Unit.Batches)
            {
                if (Batch.Status != PrintDocumentStatus.Completed)
                {
                    FirstPending = Batch;

                    break;
                }
            }

            Unit.HasPending = FirstPending != null;

            Unit.FirstBatchSheets = FirstPending != null ? FirstPending.ContentSheets + 1 : 0;

            Unit.NeedsColor = Original.Print.Color == ColorEnum.Color;
            Unit.NeedsDuplex = Original.Print.SideSelection == SideSelectionEnum.DoubleSided;

            Units.Add(Unit);
        }


        //--------------------------------------------------
        // STEP 2: Give every unit to a printer.
        //
        // The BIGGEST units are placed first ( then the small ones fill the gaps ), each one on the printer which would be
        // done with it the earliest. Nothing is queued yet, so if some unit fits nowhere, the order is simply not queued.
        //--------------------------------------------------

        List<PrintUnit> BySize = Units.FindAll(Unit => Unit.HasPending);

        if (BySize.Count == 0)
        {
            return CompleteWithoutPrinting(Job);
        }

        BySize.Sort((A, B) => B.Sheets.CompareTo(A.Sheets));

        Dictionary<PrinterWorker, int> PlannedSheets = new Dictionary<PrinterWorker, int>();
        Dictionary<PrinterWorker, int> PlannedPaper = new Dictionary<PrinterWorker, int>();

        foreach (PrintUnit Unit in BySize)
        {
            PrinterWorker Worker =
                PickWorkerByLoad
                (
                    Unit.NeedsColor,
                    Unit.NeedsDuplex,
                    Unit.FirstBatchSheets,
                    Unit.Sheets,
                    PlannedPaper,
                    PlannedSheets,
                    null,
                    null
                );

            if (Worker == null)
            {
                return false;
            }

            Unit.Worker = Worker;

            PlannedSheets[Worker] = (PlannedSheets.ContainsKey(Worker) ? PlannedSheets[Worker] : 0) + Unit.Sheets;
            PlannedPaper[Worker] = (PlannedPaper.ContainsKey(Worker) ? PlannedPaper[Worker] : 0) + Unit.FirstBatchSheets;
        }


        //--------------------------------------------------
        // STEP 3: One PrintJob ( part ) for each printer which got something, in the order of the printers.
        //--------------------------------------------------

        List<PrintJob> Parts = new List<PrintJob>();
        List<PrinterWorker> PartWorkers = new List<PrinterWorker>();

        foreach (PrinterWorker Worker in Workers)
        {
            PrintJob Part = null;

            //Units are still in the order of the prints, so the prints of a part are in that order too.
            foreach (PrintUnit Unit in Units)
            {
                if (Unit.Worker != Worker || !Unit.HasPending)
                {
                    continue;
                }

                if (Part == null)
                {
                    Part = new PrintJob();

                    Part.OrderID = Job.OrderID;
                    Part.UserID = Job.UserID;
                    Part.Username = Job.Username;

                    Part.Status = PrintJobStatus.Waiting;
                    Part.StatusMessage = "Waiting...";
                }

                //Only the batches which still have to be printed.
                foreach (PrintDocument Batch in Unit.Batches)
                {
                    if (Batch.Status != PrintDocumentStatus.Completed)
                    {
                        Part.Documents.Add(Batch);
                    }
                }
            }

            if (Part != null)
            {
                Parts.Add(Part);
                PartWorkers.Add(Worker);
            }
        }

        for (int i = 0; i < Parts.Count; i++)
        {
            Parts[i].PartNumber = i + 1;
            Parts[i].TotalParts = Parts.Count;
        }


        //--------------------------------------------------
        // STEP 4: Queue them.
        //--------------------------------------------------

        OrderProgress Progress = new OrderProgress();
        Progress.Parts.AddRange(Parts);
        OrderProgressByID[Job.OrderID] = Progress;

        for (int i = 0; i < Parts.Count; i++)
        {
            PartWorkers[i].Enqueue(Parts[i]);
        }

        Progress.AllPartsQueued = true;

        ReportOrderTimes();

        Debug.Log
        (
            $"Order {Job.OrderID} is split into {Parts.Count} part(s) over {Parts.Count} printer(s)."
        );

        return true;
    }




    //========================================================================================================================
    //Picks a printer BY LOAD ( not round-robin ) =
    //
    //Of all printers which can print the work ( working, supports the colour / duplex needed, has paper ), the one which would
    //be done the EARLIEST is chosen. Its load =
    //  the time of everything already waiting in its queue
    //  + the time of the work already planned for it ( for this order, not queued yet )
    //  + the time of this work.
    //Printers which are equally loaded are chosen in turn ( starting from NextWorkerIndex ).
    //
    //PaperNeeded   = sheets which must be in the tray for this work to start.
    //SheetsToPrint = all sheets of this work ( for the time ).
    //PlannedPaper / PlannedSheets = what is already planned for each printer by the same order ( can be null ).
    //AttemptedBy   = a PrintJob whose AttemptedPrinterIDs must be skipped ( can be null ).
    //Skip          = a printer which must not be chosen ( can be null ).
    //========================================================================================================================
    private PrinterWorker PickWorkerByLoad
    (
        bool NeedsColor,
        bool NeedsDuplex,
        int PaperNeeded,
        int SheetsToPrint,
        Dictionary<PrinterWorker, int> PlannedPaper,
        Dictionary<PrinterWorker, int> PlannedSheets,
        PrintJob AttemptedBy,
        PrinterWorker Skip
    )
    {
        PrinterWorker Best = null;
        int BestIndex = -1;
        float BestLoad = float.MaxValue;

        for (int i = 0; i < Workers.Count; i++)
        {
            int Index = (NextWorkerIndex + i) % Workers.Count;

            PrinterWorker Candidate = Workers[Index];

            if (Candidate == null || Candidate.Printer == null)
                continue;

            if (Candidate == Skip)
                continue;

            //Never a printer which has already failed this job.
            if (AttemptedBy != null && AttemptedBy.AttemptedPrinterIDs.Contains(Candidate.Printer.Name))
                continue;

            //To make sure the printer worked the last time it was given a job.
            if (!Candidate.WorkedLastTime)
                continue;

            //To make sure that if the work needs Duplex / Color support, the printer has it.
            if (NeedsColor && !Candidate.Printer.SupportsColorPrinting)
                continue;

            if (NeedsDuplex && !Candidate.Printer.SupportsDoubleSidedPrinting)
                continue;

            //To make sure that the printer has enough PagesLeft in the tray ( other work planned for it by this order included ).
            int AlreadyPlannedPaper = 0;

            if (PlannedPaper != null && PlannedPaper.ContainsKey(Candidate))
            {
                AlreadyPlannedPaper = PlannedPaper[Candidate];
            }

            if (Candidate.Printer.PagesLeft < AlreadyPlannedPaper + PaperNeeded)
            {
                Debug.Log("Printer " + Candidate.Printer.Name + " has insufficient pages for this work.");

                continue;
            }

            int AlreadyPlannedSheets = 0;

            if (PlannedSheets != null && PlannedSheets.ContainsKey(Candidate))
            {
                AlreadyPlannedSheets = PlannedSheets[Candidate];
            }

            float PPM = GetPPM(Candidate);

            float Load = GetQueueSeconds(Candidate) + ((AlreadyPlannedSheets + SheetsToPrint) / PPM) * 60f;

            //'<' ( and not '<=' ) so that on a tie the printer which comes first in the rotation keeps the work.
            if (Load < BestLoad)
            {
                BestLoad = Load;
                Best = Candidate;
                BestIndex = Index;
            }
        }

        if (Best != null)
        {
            Debug.Log
            (
                $"Compatible printer selected = {Best.Printer.Name} ( load after this work = {Mathf.RoundToInt(BestLoad)} s )"
            );

            NextWorkerIndex = (BestIndex + 1) % Workers.Count;
        }

        return Best;
    }


    //Copies what the backend knows about a batch ( its BatchID, and whether it is already printed ) into the PrintDocument.
    private void ApplySavedBatch(PrintJob Job, PrintDocument Document)
    {
        if (Job.SavedBatches == null)
        {
            return;
        }

        foreach (SavedBatch Row in Job.SavedBatches)
        {
            if (Row.PrintID != Document.Print.PrintID || Row.BatchNumber != Document.BatchNumber)
            {
                continue;
            }

            Document.BatchID = Row.BatchID;

            //Status 2 = printed. ( A batch which was 'printing' or 'failed' when the app closed is printed again from its start. )
            if (Row.Status == 2)
            {
                Document.Status = PrintDocumentStatus.Completed;
                Document.StatusMessage = "Already printed";
                Document.TimeLeft = 0;
            }

            return;
        }
    }

    //Everything of the order was already printed before the app was closed, only completing the order was left.
    private bool CompleteWithoutPrinting(PrintJob Job)
    {
        Debug.Log($"Order {Job.OrderID}: every print is already printed, so the order is completed without printing again.");

        StartCoroutine(Scene2BackendScript.CompletePrintedOrder(Job.OrderID));

        return true;
    }


    //PrinterWorker calls these when a batch starts / finishes / fails, so the backend always knows how far an order got.
    //Nothing happens for a batch which was not saved ( BatchID = 0 ).
    public void ReportBatchStarted(PrintDocument Document)
    {
        if (Document.BatchID <= 0)
        {
            return;
        }

        StartCoroutine(PrintProgressApi.SetBatchStatus(Document.BatchID, 1, ""));
        StartCoroutine(PrintProgressApi.SetPrintStatus(Document.Print.PrintID, 1));
    }

    public void ReportBatchFinished(PrintDocument Document)
    {
        if (Document.BatchID <= 0)
        {
            return;
        }

        StartCoroutine(PrintProgressApi.SetBatchStatus(Document.BatchID, 2, ""));

        //Batches of a print are printed in order, so the last batch finishing means the whole print is printed.
        if (Document.BatchNumber >= Document.TotalBatches)
        {
            StartCoroutine(PrintProgressApi.SetPrintStatus(Document.Print.PrintID, 2));
        }
    }

    public void ReportBatchFailed(PrintDocument Document, string Reason)
    {
        if (Document.BatchID <= 0)
        {
            return;
        }

        StartCoroutine(PrintProgressApi.SetBatchStatus(Document.BatchID, 3, Reason));
    }





    //Sheets which must be in a printer's tray for a PrintJob to start.
    //Only unfinished documents count, header sheets included. For a print which is split into batches only its FIRST
    //unfinished batch counts, as the tray is refilled before the next batch ( PrinterWorker waits for that ).
    private int PaperNeededForJob(PrintJob Job)
    {
        int Needed = 0;

        HashSet<int> PrintsAlreadyCounted = new HashSet<int>();

        foreach (PrintDocument Document in Job.Documents)
        {
            if (Document.Status == PrintDocumentStatus.Completed)
            {
                continue;
            }

            if (Document.IsBatched && !PrintsAlreadyCounted.Add(Document.Print.PrintID))
            {
                continue;
            }

            Needed += Document.ContentSheets + 1;
        }

        return Needed;
    }

    //Estimated seconds an unfinished document needs on a printer of this PPM ( header sheet included ).
    private float EstimateDocumentSeconds(PrintDocument Document, int PPM)
    {
        return ((Document.ContentSheets + 1) / (float)PPM) * 60f;
    }

    //Estimated seconds a job still needs ( used when its estimate hasn't been calculated yet ).
    private float EstimateJobSeconds(PrintJob Job, int PPM)
    {
        float Seconds = 0f;

        bool HasUnfinished = false;

        foreach (PrintDocument Document in Job.Documents)
        {
            if (Document.Status == PrintDocumentStatus.Completed)
            {
                continue;
            }

            HasUnfinished = true;

            Seconds += EstimateDocumentSeconds(Document, PPM);
        }

        if (HasUnfinished)
        {
            Seconds += PaddingSeconds_PerOrder;
        }

        return Seconds;
    }

    //The time ( in seconds ) which one job still needs.
    private float GetJobSecondsLeft(PrintJob Job, int PPM)
    {
        if (Job.Status == PrintJobStatus.Completed)
        {
            return 0f;
        }

        if (Job.Calculated_TimeForCompletion)
        {
            return Job.TimeLeft;
        }

        return EstimateJobSeconds(Job, PPM);
    }

    //The time ( in seconds ) which everything in a printer's queue still needs.
    private float GetQueueSeconds(PrinterWorker Worker)
    {
        int PPM = GetPPM(Worker);

        float Seconds = 0f;

        foreach (PrintJob Job in Worker.Queue.Jobs)
        {
            Seconds += GetJobSecondsLeft(Job, PPM);
        }

        return Seconds;
    }

    bool OrderNeedsColor(PrintJob Job)
    {
        foreach (PrintDocument Document in Job.Documents)
        {
            if (Document.Print.Color == ColorEnum.Color)
            {
                return true;
            }
        }

        return false;
    }
    bool OrderNeedsDuplex(PrintJob Job)
    {
        foreach (PrintDocument Document in Job.Documents)
        {
            if (Document.Print.SideSelection == SideSelectionEnum.DoubleSided)
            {
                return true;
            }
        }

        return false;
    }











    //--------------------------------------------------
    // Round-robin dispatch:
    // Order#1 -> Printer#1,
    // Order#2 -> Printer#2,
    // ... wrapping back around once every printer's had a turn.


    // Rather than trusting Printer.IsOnline (which only reflects a status
    // string fetched once at login, and goes stale if a printer's actual
    // state changes mid-session), each candidate is actively checked here
    // via a live OpenPrinter call before being handed a job - if it
    // doesn't respond, move on to the next one.
    //--------------------------------------------------



    //PrintWorker calls RedistributeJobsFromWorker() when it fails to print a document from an order.
    //In such a scenario, PrintWorker also marks itself as 'Not Working', which further sets the PrinterQueuePanel as 'Non Operational'
    //upon Refresh.

    //Note = RedistributeJobsFromWorker() is only to redistribute Waiting orders from a failed worker's queue.

    public void RedistributeJobsFromWorker
    (
        PrinterWorker FailedWorker
    )
    {
        if (FailedWorker == null)
        {
            return;
        }


        Debug.Log
        (
            $"Redistributing waiting jobs from " +
            $"{FailedWorker.Printer.Name}."
        );


        //--------------------------------------------------
        // The CURRENT failed job has already been removed
        // from FailedWorker.Queue by PrinterWorker.
        //
        // Therefore everything currently in this queue is
        // a WAITING order.
        //--------------------------------------------------

        List<PrintJob> JobsToRedistribute =
            FailedWorker.Queue.RemoveAllJobs();


        if (JobsToRedistribute.Count == 0)
        {
            Debug.Log
            (
                $"No waiting jobs to redistribute from " +
                $"{FailedWorker.Printer.Name}."
            );

            return;
        }


        //--------------------------------------------------
        // Redistribute using round-robin.
        //
        // Example:
        //
        // P1
        // P2 FAILED -> Order 5, Order 8
        // P3
        //
        // Order 5 -> P3
        // Order 8 -> P1
        //
        // This keeps redistribution even.
        //--------------------------------------------------

        foreach (PrintJob Job in JobsToRedistribute)
        {
            //Another part of this order has already failed, so the whole order has been failed. Nothing to redistribute.
            if (IsOrderFailed(Job.OrderID))
            {
                continue;
            }

            PrinterWorker Worker =
                PickNextWorker(Job);


            //--------------------------------------------------
            // No working printer exists.
            //--------------------------------------------------

            if (Worker == null)
            {
                Debug.LogWarning
                (
                    $"Could not redistribute Order " +
                    $"{Job.OrderID}. " +
                    "No working printers are available."
                );


                //The whole order is failed ( its other parts are removed from the queues, it is removed from ProcessingOrders,
                //and it is marked as Failed in the backend ).
                FailOrder(Job.OrderID, "No working printer is available.");

                continue;
            }


            //--------------------------------------------------
            // Reset the PrintJob itself.
            //--------------------------------------------------

            Job.Status =
                PrintJobStatus.Waiting;

            Job.StatusMessage =
                $"Redistributed to {Worker.Printer.Name}...";


            //--------------------------------------------------
            // Reset unfinished documents.
            //
            // Documents already physically completed remain
            // completed and will not be printed again.
            //--------------------------------------------------

            foreach (PrintDocument Document in Job.Documents)
            {
                if
                (
                    Document.Status !=
                    PrintDocumentStatus.Completed
                )
                {
                    Document.Status =
                        PrintDocumentStatus.Waiting;

                    Document.PagesPrinted =
                        0;

                    Document.StatusMessage =
                        "Waiting to print...";
                }
            }


            //--------------------------------------------------
            // Give the order to the new printer.
            //--------------------------------------------------

            Worker.Enqueue(Job);


            Debug.Log
            (
                $"Redistributed Order {Job.OrderID} " +
                $"from {FailedWorker.Printer.Name} " +
                $"to {Worker.Printer.Name}."
            );
        }


        QueueManagerScript.RefreshQueuedOrders();
    }


    //PickNextWorker() is called by RedistributeJobsFromWorker().
    //It picks the printer for a job which has to move ( by load, like QueuePrintJob() ).
    //
    //NOTE = this used to call ClearAllPrinterQueues() when no printer matched. That is gone : with an order split into parts,
    //it would have deleted the other parts of the order from the other printers' queues, and left the order stuck.
    //FailOrder() ( called by the caller ) removes exactly what has to be removed.
    PrinterWorker PickNextWorker(PrintJob Job)
    {
        //This is to check if the Workers count is 0, if yes, we do not move ahead.
        if (Workers.Count == 0)
        {
            Debug.LogWarning("0 printers available.");

            Scene2ManagerScript.MessageText.text =
                "0 printers connected\n" +
                "Go to settings and connect a printer to begin printing.";

            Scene2ManagerScript.EnableMessagePanel();

            return null;
        }

        PrinterWorker Worker =
            PickWorkerByLoad
            (
                OrderNeedsColor(Job),
                OrderNeedsDuplex(Job),
                PaperNeededForJob(Job),
                SheetsOfJob(Job),
                null,
                null,
                null,
                null
            );

        if (Worker != null)
        {
            return Worker;
        }

        //--------------------------------------------------
        // No compatible printer found.
        //--------------------------------------------------

        Debug.LogWarning
        (
            "Order of ID = " + Job.OrderID + " could not be printed. " +
            "This usually happens when no selected printer supports Duplex / Color Printing, or has insufficient number of pages left in tray."
        );

        Scene2ManagerScript.MessageText.text =
            "Order of ID = " + Job.OrderID + " could not be printed." +
            " This usually happens when no selected printer supports Duplex / Color Printing, or has insufficient number of pages left in tray.";

        Scene2ManagerScript.EnableMessagePanel();

        return null;
    }

    //All sheets ( header sheets included ) of the unfinished documents of a job.
    private int SheetsOfJob(PrintJob Job)
    {
        int Sheets = 0;

        foreach (PrintDocument Document in Job.Documents)
        {
            if (Document.Status != PrintDocumentStatus.Completed)
            {
                Sheets += Document.ContentSheets + 1;
            }
        }

        return Sheets;
    }














    //RerouteFailedJob() -> PickNextAvailableWorker()

    //--------------------------------------------------
    // Also called by a PrinterWorker but not for the Waiting Order, but for the failed Job.
    // Tries to hand the job to the next available printer instead of
    // failing the order outright.
    //--------------------------------------------------

    //Note = RerouteFailedJob() is only to rerout a Failed order from a failed worker's queue.

    public bool RerouteFailedJob
    (
        PrintJob Job,
        PrinterWorker FailedWorker,
        string Reason
    )
    {
        Debug.Log
        (
            "Inside RerouteFailedJob()"
        );


        if (Job == null)
        {
            Debug.LogError
            (
                "RerouteFailedJob() received a null Job."
            );

            return false;
        }


        if (FailedWorker == null)
        {
            Debug.LogError
            (
                $"Cannot reroute Order {Job.OrderID}: " +
                "FailedWorker is null."
            );

            return false;
        }


        //--------------------------------------------------
        // Remember that this printer has already been
        // attempted for this order.
        //--------------------------------------------------

        Job.AttemptedPrinterIDs.Add
        (
            FailedWorker.Printer.Name
        );

        Job.RetryCount++;


        //--------------------------------------------------
        // Find another working printer.
        //--------------------------------------------------

        PrinterWorker NextWorker =
            PickNextAvailableWorker
            (
                Job,
                FailedWorker
            );


        //--------------------------------------------------
        // No other printer can handle this order.
        //--------------------------------------------------

        if (NextWorker == null)
        {
            Debug.Log
            (
                "Order of ID = " + Job.OrderID + " could not be printed." +
                "This usually happens when no selected printer supports Duplex / Color Printing, or has insufficient number of pages left in tray."
            );


            Job.Status =
                PrintJobStatus.Failed;

            Job.StatusMessage =
                $"Failed on all printers: {Reason}";


            LastFailedJob =
                Job;


            //The whole order is failed ( its other parts are removed from the queues, it is removed from ProcessingOrders,
            //and it is marked as Failed in the backend ).
            FailOrder(Job.OrderID, Reason);


            return false;
        }


        Debug.LogWarning
        (
            $"Order {Job.OrderID} failed on " +
            $"{FailedWorker.Printer.Name}. " +
            $"Rerouting to {NextWorker.Printer.Name}."
        );


        //--------------------------------------------------
        // Reset unfinished documents.
        //--------------------------------------------------

        foreach (PrintDocument Document in Job.Documents)
        {
            if
            (
                Document.Status !=
                PrintDocumentStatus.Completed
            )
            {
                Document.Status =
                    PrintDocumentStatus.Waiting;

                Document.PagesPrinted =
                    0;

                Document.StatusMessage =
                    "Waiting to retry on another printer...";
            }
        }


        //--------------------------------------------------
        // Reset job state.
        //--------------------------------------------------

        Job.Status =
            PrintJobStatus.Waiting;

        Job.StatusMessage =
            $"Rerouted to {NextWorker.Printer.Name}...";


        //--------------------------------------------------
        // Queue on new printer.
        //--------------------------------------------------

        NextWorker.Enqueue(Job);


        QueueManagerScript.RefreshQueuedOrders();


        return true;
    }


    // Picks the printer for a job which failed on FailedWorker : never the failed printer, never a printer which has
    // already attempted this job, and ( like QueuePrintJob() ) the one which would be done the earliest.
    PrinterWorker PickNextAvailableWorker
    (
        PrintJob Job,
        PrinterWorker FailedWorker
    )
    {
        if (Workers.Count == 0)
        {
            return null;
        }

        return PickWorkerByLoad
        (
            OrderNeedsColor(Job),
            OrderNeedsDuplex(Job),
            PaperNeededForJob(Job),
            SheetsOfJob(Job),
            null,
            null,
            Job,
            FailedWorker
        );
    }










    //Check if Worker -> Printer has enough pages for the PrintJob.
    //Only the unfinished documents are counted, header sheets included, and only the first batch of a split print ( see PaperNeededForJob() ).
    public bool CheckIf_PrinterHas_SufficientPagesFor_PrintJob(PrinterWorker Candidate, PrintJob Job)
    {
        int TotalSheetsNeededToPrint = PaperNeededForJob(Job);

        //To make sure that the printer has enough PagesLeft in the tray to print all documents in the order.
        if (Candidate.Printer.PagesLeft < TotalSheetsNeededToPrint)
        {
            Debug.Log("Printer " + Candidate.Printer.Name + " has insufficient pages for Order of ID " + Job.OrderID);
            return false;
        }

        return true;
    }










    //JumpStartPrinter() is called when a Printer is 'fixed', so that it can again accept orders.
    //By fix, I mean that the stationery ahs taken some measures to fix the printer, and now bleievs that the print should work fine.
    public bool JumpStartPrinter(string PrinterName)
    {
        PrinterWorker Worker =
            Workers.Find
            (
                W =>
                    W != null &&
                    W.Printer != null &&
                    W.Printer.Name == PrinterName
            );


        if (Worker == null)
        {
            Debug.LogWarning
            (
                $"Could not find printer '{PrinterName}'."
            );

            return false;
        }


        Debug.Log
        (
            $"JumpStarting printer: {PrinterName}"
        );


        Worker.SetPrinterAsWorking();


        QueueManagerScript.RefreshQueuedOrders();


        //--------------------------------------------------
        // If this printer has waiting orders that were kept
        // here because there were no working printers,
        // allow it to start processing them now.
        //--------------------------------------------------

        Worker.TryStartNextJob();


        return true;
    }

    //DisablePrinter is called when a Printer is to be disabled, so that it doesn't accept orders anymore.
    public bool DisablePrinter(string PrinterName)
    {
        PrinterWorker Worker =
            Workers.Find
            (
                W =>
                    W != null &&
                    W.Printer != null &&
                    W.Printer.Name == PrinterName
            );


        if (Worker == null)
        {
            Debug.LogWarning
            (
                $"Could not find printer '{PrinterName}'."
            );

            return false;
        }


        Debug.Log
        (
            $"Manually disabling printer: {PrinterName}"
        );


        Worker.SetPrinterAsNotWorking();


        QueueManagerScript.RefreshQueuedOrders();


        return true;
    }







    //This function returns true if all printer queues are empty, else it returns false.
    public bool CheckIf_AllPrinterQueues_AreEmpty()
    {
        foreach (PrinterWorker Worker in Workers)
        {
            if (Worker.Queue.HasJobs())
            {
                return false;
            }
        }

        return true;
    }









    //To clear the Queues of all Printers once it is finalized that none of them work.
    public void ClearAllPrinterQueues()
    {
        foreach (PrinterWorker Worker in Workers)
        {
            Worker.Queue.RemoveAllJobs();
        }
    }









    //This group of function together calculate the TimeForCompletion of Each Job and Documents exactly once.

    //Flow =
    //Scene2Backend.RefreshUI() =>

    //Calculate_TimeForCompletion_OfEachJob() =>

    //GetPPM() +
    //Calculate_TimeForCompletion_ForDocument() +
    //Calculate_TimeForCompletion_ForJob().


    public void Calculate_TimeForCompletion_OfEachJob()
    {
        //Checking if atleast 1 Worker is available.
        if (Workers.Count <= 0)
        {
            return;
        }




        //A normal 'for' loop is used ( and nothing is removed from Workers here ), as removing from a list
        //inside a 'foreach' over that list throws an exception.
        for (int i = 0; i < Workers.Count; i++)
        {
            PrinterWorker Worker = Workers[i];

            //Extracting PPM from a Worker.Printer.
            int PPM = -1;
            PPM = GetPPM(Worker);

            //GetPPM() return -1 if a Worker / Printer is null.
            if (PPM == -1)
            {
                continue;
            }




            if (Worker.Queue.Jobs.Count <= 0)
            {
                continue;
            }





            foreach (PrintJob Job in Worker.Queue.Jobs)
            {
                //Countdowns only run while the job is really printing ( not while it is waiting / paused ).
                bool JobIsPrinting = Job.Status == PrintJobStatus.Printing;

                foreach (PrintDocument Document in Job.Documents)
                {
                    Calculate_TimeForCompletion_ForDocument(Document, PPM, JobIsPrinting);
                }

                Calculate_TimeForCompletion_ForJob(Job);
            }
        }

        //The estimates are fresh now, so the backend gets the new RemainingTime of every queued order ( only if it changed ).
        ReportOrderTimes();
    }

    private int GetPPM(PrinterWorker Worker)
    {
        if (Worker == null || Worker.Printer == null)
        {
            Debug.Log("This Worker / Printer doesn't exist.");

            return -1;
        }

        if (Worker.Printer.PPM <= 0)
        {
            return 10;
        }

        return Worker.Printer.PPM;
    }

    private void Calculate_TimeForCompletion_ForDocument(PrintDocument Document, int PPM, bool JobIsPrinting)
    {
        //Not including the documents which have been already completed.
        if (Document.Status == PrintDocumentStatus.Completed)
        {
            return;
        }






        //This is to make sure that we aren't calculating a document's TimeForCompletion more than once.
        if (Document.Calculated_TimeForCompletion)
        {
            //Here, we update TimeLeft of each Document.
            Update_TimeLeft_ForDocument(Document, JobIsPrinting);

            return;
        }






        float EstimatedPrintingTime = 0f;

        //ContentSheets = the sheets of THIS document ( copies included, and for a batch only its own part ). + 1 for the header.
        int PagesUsed = Document.ContentSheets + 1;
        Document.PagesNeeded = PagesUsed;

        //Calculates EstimatedPrintingTime for a document using a Worker's PPM.
        EstimatedPrintingTime = (PagesUsed / (float)PPM) * 60f;

        //No padding is added here - the flat padding is added once per order, in Calculate_TimeForCompletion_ForJob().

        //Updating a Document's TimeForCompletion.
        Document.TimeForCompletion = (int)EstimatedPrintingTime;






        Debug.Log("DocumentID " + Document.Print.PrintID + "'s TimeForCompletion = " + Document.TimeForCompletion);

        //Switching Caculated_TimeForCompletion to true to make sure it is not calculated twice.
        Document.Calculated_TimeForCompletion = true;

        Document.TimeLeft = Document.TimeForCompletion;

        Document.LastTimeLeftUpdate = Time.realtimeSinceStartup;
    }

    private void Calculate_TimeForCompletion_ForJob(PrintJob Job)
    {
        if (Job.Status == PrintJobStatus.Completed)
        {
            return;
        }





        if (Job.Calculated_TimeForCompletion)
        {
            Update_TimeLeft_ForJob(Job);

            return;
        }




        //Starting from 0, so the totals are right even if this is ever calculated again.
        Job.TimeForCompletion = 0;
        Job.PagesNeeded = 0;

        bool HasUnfinishedDocuments = false;

        foreach (PrintDocument Document in Job.Documents)
        {
            //Documents which are already printed don't need any more time.
            if (Document.Status == PrintDocumentStatus.Completed)
            {
                continue;
            }

            HasUnfinishedDocuments = true;

            Job.TimeForCompletion += Document.TimeForCompletion;

            Job.PagesNeeded += Document.PagesNeeded;
        }

        //The flat padding is added ONCE for the whole order ( not once per document ).
        if (HasUnfinishedDocuments)
        {
            Job.TimeForCompletion += (int)PaddingSeconds_PerOrder;
        }

        Debug.Log("JobID " + Job.OrderID + "'s TimeForCompletion = " + Job.TimeForCompletion);

        Job.Calculated_TimeForCompletion = true;

        Job.TimeLeft = Job.TimeForCompletion;

        //Nothing is left to wait for ( e.g. every document was already printed ).
        if (Job.TimeLeft <= 0)
        {
            Job.TimeLeft_Exhausted = true;
        }

        Job.LastTimeLeftUpdate = Time.realtimeSinceStartup;
    }





    //Returns how many WHOLE seconds have really passed since LastUpdate, and moves LastUpdate forward by exactly that much
    //( so no fraction of a second is ever lost ).
    //If the countdown isn't running ( IsCounting is false ), it returns 0, and LastUpdate is moved to 'now' so that the
    //time spent waiting / paused is never counted.

    //Why this exists = RefreshUI() ( which calls this ) doesn't run every 6 seconds - HomePage refreshing, AutomaticPrinting
    //and other things all call it, so subtracting a fixed '6' made the countdowns run too fast ( or too slow ).
    private int Consume_ElapsedSeconds(ref float LastUpdate, bool IsCounting)
    {
        float Now = Time.realtimeSinceStartup;

        if (!IsCounting)
        {
            LastUpdate = Now;

            return 0;
        }

        int WholeSeconds = (int)(Now - LastUpdate);

        if (WholeSeconds < 1)
        {
            return 0;
        }

        LastUpdate += WholeSeconds;

        return WholeSeconds;
    }

    private void Update_TimeLeft_ForDocument(PrintDocument Document, bool JobIsPrinting)
    {
        if (Document.Status == PrintDocumentStatus.Completed)
        {
            return;
        }




        bool IsCounting = JobIsPrinting && Document.Status == PrintDocumentStatus.Printing;




        //This is to calculate the seconds elapsed since last update.
        int ElapsedSeconds = Consume_ElapsedSeconds(ref Document.LastTimeLeftUpdate, IsCounting);

        if (ElapsedSeconds <= 0)
        {
            return;
        }





        //TimeLeft has already hit 0, but the document is still printing, i.e. it is taking longer than estimated.
        if (Document.TimeLeft_Exhausted)
        {
            Document.AdditionalDelay += ElapsedSeconds;

            return;
        }





        Document.TimeLeft -= ElapsedSeconds;

        if (Document.TimeLeft <= 0)
        {
            Debug.Log("DocumentID " + Document.Print.PrintID + "'s TimeLeft has hit 0.");

            //Whatever time was already used up beyond the estimate counts as additional delay.
            Document.AdditionalDelay += -Document.TimeLeft;

            Document.TimeLeft = 0;
            Document.TimeLeft_Exhausted = true;
        }
    }

    private void Update_TimeLeft_ForJob(PrintJob Job)
    {
        if (Job.Status == PrintJobStatus.Completed)
        {
            return;
        }




        bool IsCounting = Job.Status == PrintJobStatus.Printing;

        int ElapsedSeconds = Consume_ElapsedSeconds(ref Job.LastTimeLeftUpdate, IsCounting);

        if (ElapsedSeconds <= 0)
        {
            return;
        }





        //TimeLeft has already hit 0, but the job is still printing, i.e. it is taking longer than estimated.
        if (Job.TimeLeft_Exhausted)
        {
            Job.AdditionalDelay += ElapsedSeconds;

            return;
        }





        Job.TimeLeft -= ElapsedSeconds;








        if (Job.TimeLeft <= 0)
        {
            //Debug.Log("OrderID " + Job.OrderID + "'s TimeLeft has hit 0.");

            //Whatever time was already used up beyond the estimate counts as additional delay.
            Job.AdditionalDelay += -Job.TimeLeft;

            Job.TimeLeft = 0;
            Job.TimeLeft_Exhausted = true;
        }
    }



    //======================================================================================================================
    //Order progress / failing / time reporting for orders which are split into parts
    //======================================================================================================================

    //PrinterWorker calls this when a part ( PrintJob ) is completely printed.
    //Returns true ONLY for the last part of an order, and only then the worker marks the order as completed.
    //Returns false for the other parts, and for an order which has already failed.
    public bool MarkPartFinished(PrintJob Part)
    {
        if (Part == null)
        {
            return false;
        }

        OrderProgress Progress;

        if (!OrderProgressByID.TryGetValue(Part.OrderID, out Progress))
        {
            //Nothing is known about this order ( should not happen ), so it is handled like an order which isn't split.
            Debug.LogWarning("MarkPartFinished(): no progress found for Order " + Part.OrderID + ", treating it as a single part.");

            return true;
        }

        //This part belongs to an older run of the order ( e.g. it failed and was queued again ).
        if (!Progress.Parts.Contains(Part))
        {
            return false;
        }

        if (Progress.Failed)
        {
            return false;
        }

        Progress.PartsFinished++;

        Debug.Log
        (
            $"Order {Part.OrderID}: part {Part.PartNumber} of {Part.TotalParts} finished " +
            $"( {Progress.PartsFinished} / {Progress.Parts.Count} )."
        );

        if (Progress.PartsFinished >= Progress.Parts.Count)
        {
            OrderProgressByID.Remove(Part.OrderID);

            return true;
        }

        return false;
    }


    //True if this order has failed ( its parts must not be printed anymore ).
    public bool IsOrderFailed(int OrderID)
    {
        OrderProgress Progress;

        return OrderProgressByID.TryGetValue(OrderID, out Progress) && Progress.Failed;
    }


    //Fails a whole order =
    //a. It is remembered as Failed ( kept in OrderProgressByID, so a part which is still printing can't complete it ).
    //b. Its waiting parts are removed from every queue.
    //c. It is removed from ProcessingOrders, and marked as Failed in the backend.
    public void FailOrder(int OrderID, string Reason)
    {
        OrderProgress Progress;

        if (!OrderProgressByID.TryGetValue(OrderID, out Progress))
        {
            Progress = new OrderProgress();

            OrderProgressByID[OrderID] = Progress;
        }

        if (Progress.Failed)
        {
            return;
        }

        Progress.Failed = true;

        Debug.LogWarning($"Order {OrderID} failed: {Reason}");

        foreach (PrinterWorker Worker in Workers)
        {
            if (Worker != null)
            {
                Worker.Queue.RemoveWaitingJobsOfOrder(OrderID);
            }
        }

        //This order is finished here, so it must not stay in ProcessingOrders
        //( otherwise AutomaticPrinting would skip it forever if it is ever marked as Pending again ).
        EndProcessingOrder(OrderID);

        Scene2BackendScript.SetOrderAsFailed(OrderID, (GameObject)null);

        QueueManagerScript.RefreshQueuedOrders();
    }


    //Stops an order LOCALLY, without telling the backend =
    //used when the stationery marks the order as Failed by hand ( that button already tells the backend ).
    //a. The order is remembered as Failed, so a part which is still printing can't complete it.
    //b. Its waiting parts are removed from every queue.
    //c. It is removed from ProcessingOrders, so the stationery can leave the Home Page again.
    //A part which is ALREADY printing is not recalled ( it is on the printer ), it just can't complete the order.
    public void CancelOrder(int OrderID)
    {
        OrderProgress Progress;

        if (OrderProgressByID.TryGetValue(OrderID, out Progress))
        {
            Progress.Failed = true;
        }

        foreach (PrinterWorker Worker in Workers)
        {
            if (Worker != null)
            {
                Worker.Queue.RemoveWaitingJobsOfOrder(OrderID);
            }
        }

        EndProcessingOrder(OrderID);

        if (QueueManagerScript != null)
        {
            QueueManagerScript.RefreshQueuedOrders();
        }
    }


    //"Printer 2" - the position of a printer in the list of printers ( the same numbering as the Queue page ).
    public int GetPrinterNumber(PrinterWorker Worker)
    {
        return Workers.IndexOf(Worker) + 1;
    }


    //Seconds until THIS PrintJob is done =
    //the time left of every job ahead of it in the same queue + its own time left.
    //Returns -1 if the job is not in any queue.
    public int GetSecondsUntilJobDone(PrintJob Target)
    {
        foreach (PrinterWorker Worker in Workers)
        {
            if (Worker == null || !Worker.Queue.ContainsJob(Target))
            {
                continue;
            }

            int PPM = GetPPM(Worker);

            float Seconds = 0f;

            foreach (PrintJob Job in Worker.Queue.Jobs)
            {
                Seconds += GetJobSecondsLeft(Job, PPM);

                if (Job == Target)
                {
                    return Mathf.CeilToInt(Seconds);
                }
            }
        }

        return -1;
    }


    //Seconds until the WHOLE order is done =
    //the latest of its parts ( each part finishes after everything ahead of it in its own queue ).
    //With one printer this is simply the sum. Returns -1 if no part of the order is in a queue.
    public int GetSecondsUntilOrderDone(int OrderID)
    {
        float Longest = -1f;

        foreach (PrinterWorker Worker in Workers)
        {
            if (Worker == null)
            {
                continue;
            }

            int PPM = GetPPM(Worker);

            float Seconds = 0f;

            foreach (PrintJob Job in Worker.Queue.Jobs)
            {
                Seconds += GetJobSecondsLeft(Job, PPM);

                if (Job.OrderID == OrderID && Seconds > Longest)
                {
                    Longest = Seconds;
                }
            }
        }

        if (Longest < 0f)
        {
            return -1;
        }

        return Mathf.CeilToInt(Longest);
    }


    //Sends the RemainingTime ( whole minutes ) of every queued order to the backend, but only when it has changed.
    //( This used to be done by QueuedOrder, i.e. only while the Queue page existed, and it ignored the jobs ahead in the same queue. )
    //
    //Never reports 0 for an order which isn't done : 0 means 'completed' in the backend. An order which is only a few seconds
    //from done is reported as 1 minute, until it is really completed.
    private void ReportOrderTimes()
    {
        if (Scene2BackendScript == null)
        {
            return;
        }

        foreach (KeyValuePair<int, OrderProgress> Entry in OrderProgressByID)
        {
            OrderProgress Progress = Entry.Value;
            int OrderID = Entry.Key;

            if (Progress.Failed || !Progress.AllPartsQueued)
            {
                continue;
            }

            int Seconds = GetSecondsUntilOrderDone(OrderID);

            if (Seconds < 0)
            {
                continue;
            }

            int Minutes = Mathf.Max(1, Mathf.CeilToInt(Seconds / 60f));

            if (Minutes == Progress.LastReportedMinutes)
            {
                continue;
            }

            Progress.LastReportedMinutes = Minutes;

            Debug.Log("Order ID " + OrderID + " will be completed in " + Minutes + " mins.");

            OrderProgress ReportedProgress = Progress;

            StartCoroutine
            (
                Scene2BackendScript.UpdateOrderStatus_InBackend
                (
                    OrderID,
                    Minutes,
                    (Success) =>
                    {
                        if (!Success)
                        {
                            Debug.LogError("Update failed for OrderID = " + OrderID);

                            //Sent again the next time the estimates are updated.
                            ReportedProgress.LastReportedMinutes = int.MinValue;
                        }
                    }
                )
            );
        }
    }
}