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
        LogTimeLeft();
    }

    private void LogTimeLeft()
    {
        int CurrentMinutes = Mathf.CeilToInt(Job.TimeLeft / 60f);

        if (CurrentMinutes != Job.LastReportedMinutes)
        {
            Debug.Log("Order ID " + Job.OrderID + " will be completed in " + CurrentMinutes + " mins.");

            Job.LastReportedMinutes = CurrentMinutes;

            Update_RemainingTime_InBackend(CurrentMinutes);
        }

        TimeLeft.text = CurrentMinutes + " mins left";
    }

    private void Update_RemainingTime_InBackend(int CurrentMinutes)
    {
        StartCoroutine(PrinterQueuePanel_Script.Scene3BackendScript.UpdateOrderStatus_InBackend(Job.OrderID, CurrentMinutes,
        (Success) =>
        {
            if (Success)
            {
                Debug.Log("Update successful for OrderID = " + Job.OrderID);
            }
            else
            {
                Debug.LogError("Update failed for OrderID = " + Job.OrderID);
            }
        }));
    }
}
