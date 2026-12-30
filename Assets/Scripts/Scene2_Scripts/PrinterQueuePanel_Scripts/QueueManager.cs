//namespaces =
using System.Collections.Generic;
using UnityEngine;






public class QueueManager : MonoBehaviour
{
    //Script references =
    [SerializeField] Scene2Manager Scene2ManagerScript;
    [SerializeField] Scene2Backend Scene2BackendScript;
    [SerializeField] PrintManager PrintManagerScript;

    [SerializeField] ControlPanel ControlPanelScript;



    //This is the prefab used for instantiating PrinterQueuePanel.
    [SerializeField] GameObject PrinterQueuePanelPrefab;

    //This object acts as a parent to all PrinterQueuePanels.
    [SerializeField] GameObject PrinterQueuePanelsParent;



    //This is a list of PrinterQueuePanels.
    public List<PrinterQueuePanel> PrinterQueuePanel_List = new List<PrinterQueuePanel>();









    //=====================================================================================================================
    //flow = RefreshQueuedOrders -> CreatePrinterQueuePanels() -> CreatePrinterQueuePanel() -> CreatePrinterQueuePanels()
    //       -> CreateQueuedOrders() -> CreateQueuedOrder() -> QueuedOrder_Script.UpdateUI().
    //       +
    //       -> PrinterQueuePanel_Script.UpdateUI() -> UpdatePagesLeftIndicator()
    //=====================================================================================================================

    //This function is called to refresh all Queues in QueueManager page every time an order is Queued, Unqueued,
    //or when a user clicks on Queue button in HomePage, etc


    //RefreshQueuedOrders() is called by =

    //1. ClickedQueueButton()           in HomePage script.
    //2. UpdatePagesLeft_Locally()      in PrintWorker script.
    //3. QueuePrintJob()                in PrintManager script.
    //4. RedistributeJobsFromWorker()   in PrintManager script.
    //5. RerouteFailedJob()             in PrintManager script.
    //6. JumpStartPrinter()             in PrintManager script.
    //7. DisablePrinter()               in PrintManager script.
    //8. CompletePrintedOrder()         in Scene2Backend script. 


    public void RefreshQueuedOrders()
    {
        //This makes it so that the PrinterQueueManager page is disabled & enabled automatically only if it was enabled in the first place. 
        if (ControlPanelScript.CheckQueueManagerPage_ActiveStatus())
        {
            //Debug.Log("Queues refreshed.");

            //This is to clean, i.e. delete all PrinterQueue panels in QueueManager.
            DestroyAllPrinterQueuePanels();


            //After deleting, we again instantiate PrinterQueue panels based on the most recent information we have.
            CreatePrinterQueuePanels();


            //Scene2ManagerScript.DisableQueuePage();
            //Scene2ManagerScript.EnableQueuePage();
        }
    }


    //This is to create PrinterQueue panels in PrinterQueueManager.
    public void CreatePrinterQueuePanels()
    {
        PrinterQueuePanel_List.Clear();

        int PrinterNumber = 0;

        foreach (PrinterWorker Worker in PrintManagerScript.Workers)
        {
            PrinterNumber++;
            CreatePrinterQueuePanel(Worker, PrinterNumber);
        }
    }


    //This function is called by CreatePrinterQueuePanels().
    private void CreatePrinterQueuePanel(PrinterWorker Worker, int PrinterNumber)
    {
        GameObject PrinterQueuePanel = Instantiate(PrinterQueuePanelPrefab, PrinterQueuePanelsParent.transform);
        PrinterQueuePanel PrinterQueuePanelScript = PrinterQueuePanel.GetComponent<PrinterQueuePanel>();

        PrinterQueuePanel_List.Add(PrinterQueuePanelScript);

        PrinterQueuePanelScript.SetRequiredScripts(Scene2BackendScript, this, PrintManagerScript);
        PrinterQueuePanelScript.SetPrintWorker(Worker, PrinterNumber);

        //This is to create the QueuedOrder panels inside each PrinterQueue panel.
        PrinterQueuePanelScript.CreateQueuedOrders();

        PrinterQueuePanelScript.UpdateUI();
    }











    //This function is called by ClickedPreviousPageButton() & RefreshQueuedOrders().
    //It is used to delete all PrinterQueuePanels before leaving PrinterQueueManager page.
    private void DestroyAllPrinterQueuePanels()
    {
        foreach (Transform Child in PrinterQueuePanelsParent.transform)
        {
            Destroy(Child.gameObject);
        }
    }

}