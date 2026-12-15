using System;
using UnityEngine;


[System.Serializable]

public class PrintDocument
{
    // Actual print data
    public PrintDetails Print;





    // Runtime status
    public PrintDocumentStatus Status = PrintDocumentStatus.Waiting;





    // Printing progress
    public int PagesPrinted;

    public float Progress
    {
        get
        {
            if (Print == null || PageCount <= 0)
                return 0f;

            return Mathf.Clamp01((float)PagesPrinted / PageCount);
        }
    }


    public string StatusMessage = "Waiting...";






    //================================================================
    //Batch stuff
    //
    //A PrintDocument is ONE thing which is sent to the printer ( with its own header ).
    //Normally it is a whole print. When a print is too big for one go ( see PrintPlanner ), it is split into
    //several PrintDocuments ( batches ) which all point to the same PrintDetails.
    //
    //All of these have defaults which mean 'the whole print', so a PrintDocument which was never split
    //behaves exactly as it always did.
    //================================================================

    //"Print 3 of 7" ( 1-based ).
    public int PrintOrdinal = 1;
    public int PrintsInOrder = 1;

    //"Batch 2 of 5" ( 1-based ).
    public int BatchNumber = 1;
    public int TotalBatches = 1;

    //The pages of the PDF which belong to this batch ( 1-based, inclusive ). PageEnd = 0 means 'up to the last page'.
    public int PageStart = 1;
    public int PageEnd = 0;

    //Which copies this batch prints ( 1-based, inclusive ). CopyTo = 0 means 'all copies'.
    public int CopyFrom = 1;
    public int CopyTo = 0;

    //How many copies this batch prints. 0 means 'Print.Copies'.
    public int BatchCopies = 0;

    //How many sheets this batch uses ( copies included, header NOT included ). -1 means 'EffectiveSheets x Copies'.
    public int BatchSheets = -1;

    //The row of this batch in the backend's PrintBatches table ( 0 = not saved, then its progress isn't reported ).
    public int BatchID = 0;





    public bool IsBatched
    {
        get { return TotalBatches > 1; }
    }

    public int FirstPage
    {
        get { return Mathf.Max(1, PageStart); }
    }

    public int LastPage
    {
        get { return PageEnd > 0 ? PageEnd : (Print != null ? Print.Pages : 0); }
    }

    //Number of pages of the PDF which this document prints ( for ONE copy ).
    public int PageCount
    {
        get { return Mathf.Max(0, LastPage - FirstPage + 1); }
    }

    //True if only a part of the PDF is printed by this document.
    public bool HasPageRange
    {
        get { return Print != null && (FirstPage > 1 || LastPage < Print.Pages); }
    }

    public int EffectiveCopies
    {
        get
        {
            if (BatchCopies > 0)
                return BatchCopies;

            return Print != null ? Mathf.Max(1, Print.Copies) : 1;
        }
    }

    //Sheets of paper this document uses, copies included ( the header sheet is NOT included, it is always + 1 ).
    public int ContentSheets
    {
        get
        {
            if (BatchSheets >= 0)
                return BatchSheets;

            return Print.EffectiveSheets * Print.Copies;
        }
    }






    //================================================================
    //Time stuff ( all in seconds )
    //================================================================

    //This is the amount of time it will take for this Document to be printed.
    public int TimeForCompletion;

    //This is a bool which is switched on when TimeForCompletion is successfully calculated.
    //This exists so that TimeForCompletion of each Document is calculated only once.
    public bool Calculated_TimeForCompletion = false;

    //This is TimeLeft ( currently ) for the completion of this Document.
    public int TimeLeft;

    //This bool is switched on when TimeLeft hits 0;
    public bool TimeLeft_Exhausted = false;

    //This variable takes into account any delay, i.e. the time difference between TimeForCompletion 
    //& the actual time this Job stays in a queue.
    public int AdditionalDelay = 0;

    //The ( real ) time at which TimeLeft was last updated.
    //PrintManager uses it to subtract the time which has REALLY passed, no matter how often it is called.
    public float LastTimeLeftUpdate;





    //This is the amount of pages which will be needed to print this document.
    public int PagesNeeded;






    public PrintDocument(PrintDetails printDetails)
    {
        Print = printDetails;
    }


    //Clears all time estimates, so they are calculated again ( e.g. when the job moves to a printer with a different PPM ).
    public void ResetTimeEstimates()
    {
        TimeForCompletion = 0;
        Calculated_TimeForCompletion = false;

        TimeLeft = 0;
        TimeLeft_Exhausted = false;

        AdditionalDelay = 0;

        PagesNeeded = 0;

        LastTimeLeftUpdate = Time.realtimeSinceStartup;
    }
}



public enum PrintDocumentStatus
{
    Waiting,

    Downloading,

    Downloaded,

    Printing,

    Completed,

    Failed,

    Cancelled
}