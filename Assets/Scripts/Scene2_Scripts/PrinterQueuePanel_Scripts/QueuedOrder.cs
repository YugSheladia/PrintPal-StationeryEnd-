//namespaces =
using UnityEngine;
using TMPro;





public class QueuedOrder : MonoBehaviour
{
    PrintJob Job;
    PrinterQueuePanel PrinterQueuePanel_Script;





    //UI stuff =
    [SerializeField] public TMP_Text OrderID;

    [SerializeField] public TMP_Text TimeLeft;


    [SerializeField] public TMP_Text Delay;
    [SerializeField] GameObject Delay_TMP_Object;






    public void SetRequiredScripts(PrinterQueuePanel PrinterQueuePanelScript)
    {
        this.PrinterQueuePanel_Script = PrinterQueuePanelScript;
    }





    public void SetPrintJob(PrintJob Job)
    {
        this.Job = Job;
    }







    public void UpdateUI()
    {
        ShowTimeLeft();
    }



    //This ONLY shows the time on screen. It no longer sends anything to the backend.
    //
    //Why = the backend's RemainingTime is now reported by PrintManager.ReportOrderTimes(), which runs whenever the
    //estimates are updated. Reporting from here meant that the time was only reported while the Queue page was open,
    //and it ignored the jobs which are ahead of this one in the same queue.
    //
    //The time shown is the time until THIS job ( i.e. this printer's part of the order ) is done =
    //the time left of every job ahead of it in the same queue + this job's own time left.
    private void ShowTimeLeft()
    {
        if (Job == null)
        {
            return;
        }

        int SecondsLeft = Job.TimeLeft;

        if (PrintManager.Instance != null)
        {
            int SecondsUntilDone = PrintManager.Instance.GetSecondsUntilJobDone(Job);

            //-1 means the job is not in any queue ( anymore ), so its own time is shown.
            if (SecondsUntilDone >= 0)
            {
                SecondsLeft = SecondsUntilDone;
            }
        }

        int CurrentMinutes = Mathf.CeilToInt(SecondsLeft / 60f);

        //UI
        TimeLeft.text = CurrentMinutes + " mins left";
    }
}