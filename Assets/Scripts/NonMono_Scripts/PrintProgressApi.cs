//namespaces =
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;





//One batch of an order, as it is saved in the backend ( PrintBatches table ).
//Status = 0 waiting, 1 printing, 2 printed, 3 failed.
[Serializable]
public class SavedBatch
{
    public int BatchID;

    public int OrderID;
    public int PrintID;

    public int BatchNumber;
    public int TotalBatches;

    public int PageStart;
    public int PageEnd;

    public int CopyFrom;
    public int CopyTo;

    public int Sheets;

    public int Status;
}

[Serializable]
public class SavedBatchesResponse
{
    public bool Success;
    public string Message;
    public List<SavedBatch> Batches;
}

[Serializable]
public class SaveBatchesRequest
{
    public int OrderID;
    public List<SavedBatch> Batches;
}

[Serializable]
public class BatchStatusRequest
{
    public int BatchID;
    public int Status;
    public string FailureReason;
}

[Serializable]
public class PrintStatusRequest
{
    public int PrintID;
    public int Status;
}

[Serializable]
public class OrderProgressRequest
{
    public int OrderID;
}





//Talks to routes/printBatches.js, so that the backend always knows which batches / prints of an order are printed.
//If the app is closed in the middle of an order, it can then continue with the batches which are left.
//
//Nothing here is allowed to stop printing : if the backend can't be reached, a warning is logged and the order is printed
//as it always was ( from the start, without saving its progress ).
public static class PrintProgressApi
{
    private const string ServerURL = "https://printpal-backend.onrender.com";





    //Called ( with 'yield return' ) by Scene3Backend.CreatePrintJob() right BEFORE the job is queued.
    //
    //1. Works out how every print of the order will be split ( PrintPlanner ).
    //2. Asks the backend what it already knows about this order.
    //3. If it knows exactly this plan, its progress is used ( batches which are already printed will be skipped ).
    //   Otherwise ( a new order, or the plan has changed ), the plan is saved and everything is printed from the start.
    public static IEnumerator Prepare(PrintJob Job)
    {
        Job.SavedBatches = null;

        List<SavedBatch> Plan = BuildPlan(Job);

        if (Plan.Count == 0)
        {
            yield break;
        }



        //--------------------------------------------------
        // What does the backend know?
        //--------------------------------------------------

        bool Ok = false;
        string Text = "";

        yield return Send
        (
            "GET",
            "/order/batches/" + Job.OrderID,
            null,
            (Success, Result) => { Ok = Success; Text = Result; }
        );

        if (!Ok)
        {
            Debug.LogWarning("Could not read the saved batches of Order " + Job.OrderID + ", printing without saving progress. " + Text);

            yield break;
        }

        SavedBatchesResponse Saved = Parse(Text);

        if (Saved != null && Saved.Success && Saved.Batches != null && Matches(Plan, Saved.Batches))
        {
            Job.SavedBatches = Saved.Batches;

            int Printed = 0;

            foreach (SavedBatch Row in Saved.Batches)
            {
                if (Row.Status == 2)
                {
                    Printed++;
                }
            }

            Debug.Log("Order " + Job.OrderID + ": " + Printed + " of " + Saved.Batches.Count + " batches are already printed.");

            yield break;
        }



        //--------------------------------------------------
        // New order ( or a different plan ) : save the plan.
        //--------------------------------------------------

        SaveBatchesRequest Request = new SaveBatchesRequest();

        Request.OrderID = Job.OrderID;
        Request.Batches = Plan;

        yield return Send
        (
            "POST",
            "/order/batches/save",
            JsonUtility.ToJson(Request),
            (Success, Result) => { Ok = Success; Text = Result; }
        );

        if (!Ok)
        {
            Debug.LogWarning("Could not save the batches of Order " + Job.OrderID + ", printing without saving progress. " + Text);

            yield break;
        }

        SavedBatchesResponse Created = Parse(Text);

        if (Created != null && Created.Success && Created.Batches != null && Created.Batches.Count == Plan.Count)
        {
            Job.SavedBatches = Created.Batches;
        }
        else
        {
            Debug.LogWarning("The backend's answer for the batches of Order " + Job.OrderID + " could not be used, printing without saving progress.");
        }
    }





    //How every print of the order is split. A print which fits is just 1 batch.
    private static List<SavedBatch> BuildPlan(PrintJob Job)
    {
        List<SavedBatch> Plan = new List<SavedBatch>();

        foreach (PrintDocument Document in Job.Documents)
        {
            List<PrintPlanner.PlannedBatch> Batches = PrintPlanner.PlanBatches(Document.Print, PrintManager.SheetLimit);

            foreach (PrintPlanner.PlannedBatch Batch in Batches)
            {
                SavedBatch Row = new SavedBatch();

                Row.OrderID = Job.OrderID;
                Row.PrintID = Document.Print.PrintID;

                Row.BatchNumber = Batch.BatchNumber;
                Row.TotalBatches = Batches.Count;

                Row.PageStart = Batch.PageStart;
                Row.PageEnd = Batch.PageEnd;

                Row.CopyFrom = Batch.CopyFrom;
                Row.CopyTo = Batch.CopyTo;

                Row.Sheets = Batch.Sheets;

                Plan.Add(Row);
            }
        }

        return Plan;
    }


    //True if the saved batches are exactly the planned ones ( same prints, same pages and copies ).
    private static bool Matches(List<SavedBatch> Plan, List<SavedBatch> Saved)
    {
        if (Plan.Count != Saved.Count)
        {
            return false;
        }

        foreach (SavedBatch Wanted in Plan)
        {
            bool Found = false;

            foreach (SavedBatch Row in Saved)
            {
                if (
                    Row.PrintID == Wanted.PrintID &&
                    Row.BatchNumber == Wanted.BatchNumber &&
                    Row.TotalBatches == Wanted.TotalBatches &&
                    Row.PageStart == Wanted.PageStart &&
                    Row.PageEnd == Wanted.PageEnd &&
                    Row.CopyFrom == Wanted.CopyFrom &&
                    Row.CopyTo == Wanted.CopyTo
                )
                {
                    Found = true;

                    break;
                }
            }

            if (!Found)
            {
                return false;
            }
        }

        return true;
    }





    //Progress reports. They are started without waiting for them ( StartCoroutine ), and never throw.

    public static IEnumerator SetBatchStatus(int BatchID, int Status, string FailureReason)
    {
        BatchStatusRequest Request = new BatchStatusRequest();

        Request.BatchID = BatchID;
        Request.Status = Status;
        Request.FailureReason = FailureReason;

        yield return Send
        (
            "POST",
            "/order/batch/status",
            JsonUtility.ToJson(Request),
            (Success, Result) =>
            {
                if (!Success)
                {
                    Debug.LogWarning("Could not save the status of batch " + BatchID + ". " + Result);
                }
            }
        );
    }

    public static IEnumerator SetPrintStatus(int PrintID, int Status)
    {
        PrintStatusRequest Request = new PrintStatusRequest();

        Request.PrintID = PrintID;
        Request.Status = Status;

        yield return Send
        (
            "POST",
            "/print/status",
            JsonUtility.ToJson(Request),
            (Success, Result) =>
            {
                if (!Success)
                {
                    Debug.LogWarning("Could not save the status of print " + PrintID + ". " + Result);
                }
            }
        );
    }

    //Sets every print and batch of an order back to 'waiting'. Called once the order is completed, so that if the same order
    //is ever printed again ( marked Pending again ), it is printed from the start and not skipped as 'already printed'.
    public static IEnumerator ResetProgress(int OrderID)
    {
        OrderProgressRequest Request = new OrderProgressRequest();

        Request.OrderID = OrderID;

        yield return Send
        (
            "POST",
            "/order/reset-progress",
            JsonUtility.ToJson(Request),
            (Success, Result) =>
            {
                if (!Success)
                {
                    Debug.LogWarning("Could not reset the progress of Order " + OrderID + ". " + Result);
                }
            }
        );
    }





    private static SavedBatchesResponse Parse(string Text)
    {
        try
        {
            return JsonUtility.FromJson<SavedBatchesResponse>(Text);
        }
        catch (Exception Error)
        {
            Debug.LogWarning("Could not read the backend's answer: " + Error.Message);

            return null;
        }
    }


    private static IEnumerator Send(string Method, string Path, string Json, Action<bool, string> Done)
    {
        using (UnityWebRequest Web = new UnityWebRequest(ServerURL + Path, Method))
        {
            if (Json != null)
            {
                Web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(Json));

                Web.SetRequestHeader("Content-Type", "application/json");
            }

            Web.downloadHandler = new DownloadHandlerBuffer();

            yield return Web.SendWebRequest();

            if (Web.result == UnityWebRequest.Result.Success)
            {
                Done(true, Web.downloadHandler.text);
            }
            else
            {
                Done(false, Web.error + " " + Web.downloadHandler.text);
            }
        }
    }
}