//namespaces =
using System.Collections;
using TMPro;
using UnityEngine;








public class HomePage : MonoBehaviour
{
    //Script references =
    [SerializeField] Scene2Manager Scene2ManagerScript;
    [SerializeField] Scene2Backend Scene2BackendScript;

    [SerializeField] OrderStatusManager OrderStatusManagerScript;
    [SerializeField] RevenuePageManager RevenuePageManagerScript;

    [SerializeField] PrintManager PrintManagerScript;
    [SerializeField] PrinterStatusManager PrinterStatusManagerScript;





    //*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*
    //Stationery store section UI Elements -
    //*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*

    //This displays the name of the stationery in the home screen.
    [SerializeField] TMP_Text StationeryName;



    //The app reads the database and sets the StationeryIsOperational to the correct value.
    bool StationeryIsOperational = false;

    //These are the panels which indicate weather the Stationery is Operational or not.
    [SerializeField] public GameObject Stationery_Operational;
    [SerializeField] public GameObject Stationery_NonOperational;









    //A toggle image to indicate whether Automatic Printing is On / Off.
    [SerializeField] public GameObject AutomaticPrinting_ToggleOn;
    [SerializeField] public GameObject AutomaticPrinting_ToggleOff;


    //A simple animation to indicate that the app is working.
    [SerializeField] public GameObject LoadingIcon;













    //==================================
    //'Search by' UI elements =
    //==================================

    //Dropdown reference.
    [SerializeField] TMP_Dropdown IDSwitchDropdown;

    [SerializeField] TMP_InputField SearchInputfield;

    //An enum to decide whether to search an order through OrderID or through UserID.
    enum IDToSearchBy
    {
        SearchByOrderID,
        SearchByUserID
    }

    IDToSearchBy IDToSearchByEnum = IDToSearchBy.SearchByOrderID;









    //================
    // Order sutff =
    //================

    //Enum
    public enum Status
    {
        Pending,
        Printed,
        Collected,
        Failed,
        Archived
    }

    public Status CurrentlySelectedStatus = Status.Pending;

    //Total orders left in each category, i.e. Pending, Printed, Collected.
    public int TotalPendingOrders;
    public int TotalPrintedOrders;
    public int TotalCollectedOrders;
    public int TotalFailedOrders;
    public int TotalArchivedOrders;

    [SerializeField] public TMP_Text TotalPendingOrdersText;
    [SerializeField] public TMP_Text TotalPrintedOrdersText;
    [SerializeField] public TMP_Text TotalCollectedOrdersText;
    [SerializeField] public TMP_Text TotalFailedOrdersText;
    [SerializeField] public TMP_Text TotalArchivedOrdersText;











    //==================================
    //UI of PrinterStatus panel =
    //==================================
    [SerializeField] public TMP_Text TotalConnectedPrinters;
    [SerializeField] public TMP_Text TotalWorkingPrinters;

    //This text is displayed if there are 0 printers selected.
    [SerializeField] public GameObject NoPrintersConnected;


    //No longer using this.
    //This is a bool which is used to remember if the PrinterStatusPanelScroll is currently enabled or disabled.
    //private bool PrinterStatusPanelActive = false;

    //This is a reference to PrinterStatusPanelScroll itself.
    [SerializeField] private GameObject PrinterStatusPanelScroll;







    //=============================
    //Control panel stuff =
    //=============================







    //Exclamation mark on Queue button if any printer is in Caution.
    [SerializeField] GameObject Exclamation_ForPagesLeft;









    //Flow = 
    //Scene2Manager.Start() -> Scene2Manager.IntializeHomePagePanel() ->
    //StartHomePage() -> InitializeHomePage() -> AutomaticPrinting()



    //StartHomePage() is called by InitializeHomePagePanel() inside Scene2Manager.
    public void StartHomePage()
    {
        //Debug.Log("StartHomePage");

        StationeryName.text = Script1.StationeryInfoObject.StationeryName;
        TotalConnectedPrinters.text = "Connected printers : " + Script1.SelectedPrinters.Count;

        //Updating the Operationality of the Stationery.
        StartCoroutine(SetStationeryOperationalTo(Script1.Stationery_IsOperational_bool));

        StartCoroutine(InitializeHomePage());
    }

    //InitializeHomePage() is called by StartHomePage(), and is different than the InitializseHomePagePanel() in Scene2Manager.
    IEnumerator InitializeHomePage()
    {
        //Debug.Log("InitializeHomePage()");

        // Initial refresh
        yield return StartCoroutine
        (
            Scene2BackendScript.Coroutine_RefreshUI()
        );

        AutomaticPrinting();
    }

    //AutomaticPrinting is called by InitialiseHomePage().
    public void AutomaticPrinting()
    {
        //Debug.Log("AutomaticPrinting()");

        //here, we depend on Sciprt1's AutomaticPrinting bool because it is set to false by default.
        //We want to make sure that the AutomaticPrinting bool is disabled by default every time a user logs in.

        // Only start polling if Automatic Printing is enabled
        if (Script1.GetAutomaticPrintingValue())
        {
            //Debug.Log("Automatic Printing = true.");

            Scene2BackendScript.StopHomePageRefreshing();

            Scene2BackendScript.StartAutomaticPrinting();
        }
        else
        {
            //Debug.Log("Automatic Printing = false.");

            Scene2BackendScript.StopAutomaticPrinting();

            Scene2BackendScript.StartHomePageRefreshing();
        }
    }













    //==============================================
    //Stationery Operational button stuff =
    //==============================================

    //Called when a user clicks on Open Stationery button.
    public void Clicked_Stationery_Open()
    {
        if (StationeryIsOperational == true)
        {
            Debug.Log("Stationery is already Open");

            return;
        }

        StartCoroutine(SetStationeryOperationalTo(true));
    }

    //Called when a user clicks on Close Stationery button.
    public void Clicked_Stationery_Close()
    {
        if (StationeryIsOperational == false)
        {
            Debug.Log("Stationery is already Close");

            return;
        }

        StartCoroutine(SetStationeryOperationalTo(false));
    }

    //Calls the SetStationeryOperational() coroutine.
    IEnumerator SetStationeryOperationalTo(bool isOperational)
    {
        if (StationeryIsOperational == isOperational)
        {
            //Debug.Log("Stationery's Operationality is already " + isOperational);
            yield break;
        }

        Scene2ManagerScript.EnableInvisiblePanel();

        bool Success = false;
        yield return StartCoroutine(Scene2BackendScript.SetStationeryOperational(Script1.StationeryInfoObject.StationeryID, isOperational, Result => Success = Result));

        if (Success)
        {
            StationeryIsOperational = isOperational;
            Script1.Stationery_IsOperational_bool = isOperational;

            Update_Stationery_IsOperational_UI();

            Scene2ManagerScript.DisableInvisiblePanel();
        }
        else
        {
            Scene2ManagerScript.DisableAllPanels();

            Scene2ManagerScript.MessageText.text = "Something went wrong, please try again later.";
            Scene2ManagerScript.EnableMessagePanel();
        }
    }

    //Called to Update Stationery Open / Close UI =
    public void Update_Stationery_IsOperational_UI()
    {
        Stationery_Operational.SetActive(Script1.Stationery_IsOperational_bool);
        Stationery_NonOperational.SetActive(!Script1.Stationery_IsOperational_bool);
    }












    //=============================================================
    // HomePage Buttons 
    //=============================================================


    //Order buttons =
    public void ClickedPendingOrdersButton()
    {
        CurrentlySelectedStatus = Status.Pending;

        StartCoroutine(ClickedPendingOrdersButtonCoroutine());
    }
    IEnumerator ClickedPendingOrdersButtonCoroutine()
    {
        Scene2ManagerScript.EnableInvisiblePanel();

        bool Success = false;

        yield return StartCoroutine
        (
            Scene2BackendScript.GetPendingOrders
            (
                Script1.StationeryInfoObject.StationeryID,
                Result => Success = Result
            )
        );

        if (!Success)
        {
            Scene2ManagerScript.DisableAllPanels();

            Scene2ManagerScript.MessageText.text = "Something went wrong, try again later.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        if (Scene2BackendScript.ConfirmedOrders.Orders.Length <= 0)
        {
            Scene2ManagerScript.DisableInvisiblePanel();

            Scene2ManagerScript.MessageText.text = "No Pending orders currently exist.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        //This helps in knowing which type of OrderPanels are being instantiated in OrderStatusManager.
        OrderStatusManagerScript.CurrentStatus = OrderStatusManager.CurrentStatus_OfAllOrders.Pending;

        RememberOpenedStatusList();

        OrderStatusManagerScript.CreateOrderStatusPanels();

        Scene2ManagerScript.DisableAllPanels();
        Scene2ManagerScript.EnableOrdersPage();
    }
    public void ClickedPrintedOrdersButton()
    {
        CurrentlySelectedStatus = Status.Printed;

        StartCoroutine(ClickedPrintedOrdersButtonCoroutine());
    }
    IEnumerator ClickedPrintedOrdersButtonCoroutine()
    {
        Scene2ManagerScript.EnableInvisiblePanel();

        bool Success = false;

        yield return StartCoroutine
        (
            Scene2BackendScript.GetCompletedOrders
            (
                Script1.StationeryInfoObject.StationeryID,
                Result => Success = Result
            )
        );

        Scene2ManagerScript.DisableInvisiblePanel();

        if (!Success)
        {
            Scene2ManagerScript.DisableAllPanels();

            Scene2ManagerScript.MessageText.text = "Something went wrong, try again later.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        if (Scene2BackendScript.ConfirmedOrders.Orders.Length <= 0)
        {
            Scene2ManagerScript.DisableInvisiblePanel();

            Scene2ManagerScript.MessageText.text = "No Printed orders currently exist.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        //This helps in knowing which type of OrderPanels are being instantiated in OrderStatusManager.
        OrderStatusManagerScript.CurrentStatus = OrderStatusManager.CurrentStatus_OfAllOrders.Printed;

        RememberOpenedStatusList();

        OrderStatusManagerScript.CreateOrderStatusPanels();

        Scene2ManagerScript.DisableAllPanels();
        Scene2ManagerScript.EnableOrdersPage();
    }
    public void ClickedCollectedOrdersButton()
    {
        CurrentlySelectedStatus = Status.Collected;

        StartCoroutine(ClickedCollectedOrdersButtonCoroutine());
    }
    IEnumerator ClickedCollectedOrdersButtonCoroutine()
    {
        Scene2ManagerScript.EnableInvisiblePanel();

        bool Success = false;

        yield return StartCoroutine
        (
            Scene2BackendScript.GetCollectedOrders
            (
                Script1.StationeryInfoObject.StationeryID,
                Result => Success = Result
            )
        );

        Scene2ManagerScript.DisableInvisiblePanel();

        if (!Success)
        {
            Scene2ManagerScript.DisableAllPanels();

            Scene2ManagerScript.MessageText.text = "Something went wrong, try again later.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        if (Scene2BackendScript.ConfirmedOrders.Orders.Length <= 0)
        {
            Scene2ManagerScript.DisableInvisiblePanel();

            Scene2ManagerScript.MessageText.text = "No Collected orders currently exist.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        //This helps in knowing which type of OrderPanels are being instantiated in OrderStatusManager.
        OrderStatusManagerScript.CurrentStatus = OrderStatusManager.CurrentStatus_OfAllOrders.Collected;

        RememberOpenedStatusList();

        OrderStatusManagerScript.CreateOrderStatusPanels();

        Scene2ManagerScript.DisableAllPanels();
        Scene2ManagerScript.EnableOrdersPage();
    }
    public void ClickedFailedOrdersButton()
    {
        CurrentlySelectedStatus = Status.Failed;

        StartCoroutine(ClickedFailedOrdersButtonCoroutine());
    }
    IEnumerator ClickedFailedOrdersButtonCoroutine()
    {
        Scene2ManagerScript.EnableInvisiblePanel();

        bool Success = false;

        yield return StartCoroutine
        (
            Scene2BackendScript.GetFailedOrders
            (
                Script1.StationeryInfoObject.StationeryID,
                Result => Success = Result
            )
        );

        Scene2ManagerScript.DisableInvisiblePanel();

        if (!Success)
        {
            Scene2ManagerScript.DisableAllPanels();

            Scene2ManagerScript.MessageText.text = "Something went wrong, try again later.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        if (Scene2BackendScript.ConfirmedOrders.Orders.Length <= 0)
        {
            Scene2ManagerScript.DisableInvisiblePanel();

            Scene2ManagerScript.MessageText.text = "No Failed orders currently exist.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        //This helps in knowing which type of OrderPanels are being instantiated in OrderStatusManager.
        OrderStatusManagerScript.CurrentStatus = OrderStatusManager.CurrentStatus_OfAllOrders.Failed;

        RememberOpenedStatusList();

        OrderStatusManagerScript.CreateOrderStatusPanels();

        Scene2ManagerScript.DisableAllPanels();
        Scene2ManagerScript.EnableOrdersPage();
    }
    public void ClickedArchivedOrdersButton()
    {
        CurrentlySelectedStatus = Status.Archived;

        StartCoroutine(ClickedArchivedOrdersButtonCoroutine());
    }
    IEnumerator ClickedArchivedOrdersButtonCoroutine()
    {
        Scene2ManagerScript.EnableInvisiblePanel();

        bool Success = false;

        yield return StartCoroutine
        (
            Scene2BackendScript.GetArchivedOrders
            (
                Script1.StationeryInfoObject.StationeryID,
                Result => Success = Result
            )
        );

        Scene2ManagerScript.DisableInvisiblePanel();

        if (!Success)
        {
            Scene2ManagerScript.DisableAllPanels();

            Scene2ManagerScript.MessageText.text = "Something went wrong, try again later.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        if (Scene2BackendScript.ConfirmedOrders.Orders.Length <= 0)
        {
            Scene2ManagerScript.DisableInvisiblePanel();

            Scene2ManagerScript.MessageText.text = "No Archived orders currently exist.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        //This helps in knowing which type of OrderPanels are being instantiated in OrderStatusManager.
        OrderStatusManagerScript.CurrentStatus = OrderStatusManager.CurrentStatus_OfAllOrders.Archived;

        RememberOpenedStatusList();

        OrderStatusManagerScript.CreateOrderStatusPanels();

        Scene2ManagerScript.DisableAllPanels();
        Scene2ManagerScript.EnableOrdersPage();
    }


    //Looks up the Curent Status of orders selected by the user, and displays the total number of orders of that particular status.
    public void DisplayTotalOrders_OfEachStatus()
    {
        //Debug.Log("Displaying Total orders of each status...");

        TotalPendingOrdersText.text = TotalPendingOrders.ToString();

        TotalPrintedOrdersText.text = TotalPrintedOrders.ToString();

        TotalCollectedOrdersText.text = TotalCollectedOrders.ToString();

        TotalFailedOrdersText.text = TotalFailedOrders.ToString();

        TotalArchivedOrdersText.text = TotalArchivedOrders.ToString();
    }








    //================================================
    //Keeping an OPEN orders page up to date.
    //================================================
    //
    //Flow = Scene2Backend.Coroutine_RefreshUI() ( every ~5 seconds ) -> Coroutine_RefreshOpenOrdersPage().
    //
    //RefreshUI already knows how many orders of each status exist ( TotalPendingOrders etc. ).
    //If the number for the list that is on screen is different from what it was when that list was loaded, something arrived / left,
    //so the list is downloaded again and the panels are brought in line with it ( see OrderStatusManager.SyncOrderPanels() ).
    //Why the count and not simply downloading the list every time: a list costs 3 extra requests per order, every 5 seconds.

    //True only while the page shows a Pending / Printed / Collected / Failed / Archived list. Search results are never auto-refreshed.
    bool OrdersPageShowsStatusList = false;

    //Which status the page shows, and how many orders of it existed when it was loaded / last refreshed.
    Status OrdersPageStatus = Status.Pending;
    int OrdersPageLastCount = 0;

    //Stops two refreshes of the page from overlapping.
    bool IsSyncingOrdersPage = false;

    //Called by every Clicked...OrdersButtonCoroutine() just before the panels of a status list are created.
    void RememberOpenedStatusList()
    {
        OrdersPageShowsStatusList = true;
        OrdersPageStatus = CurrentlySelectedStatus;
        OrdersPageLastCount = GetTotalOrdersOf(OrdersPageStatus);
    }

    int GetTotalOrdersOf(Status StatusToCount)
    {
        switch (StatusToCount)
        {
            case Status.Pending: return TotalPendingOrders;
            case Status.Printed: return TotalPrintedOrders;
            case Status.Collected: return TotalCollectedOrders;
            case Status.Failed: return TotalFailedOrders;
            case Status.Archived: return TotalArchivedOrders;
        }

        return 0;
    }

    //Called by Scene2Backend.Coroutine_RefreshUI(), which runs it ( StartCoroutine on Scene2Backend, because it always stays active,
    //while this object may be switched off when the orders page is open ).
    public IEnumerator Coroutine_RefreshOpenOrdersPage()
    {
        if (IsSyncingOrdersPage)
        {
            yield break;
        }

        //Only a status list ( not search results ), only while it is on screen.
        if (!OrdersPageShowsStatusList || !OrderStatusManagerScript.IsOrdersPageOpen())
        {
            yield break;
        }

        //Not in the middle of the user changing orders.
        if (OrderStatusManagerScript.IsBusy || Scene2BackendScript.CheckFor_OngoingTransaction)
        {
            yield break;
        }

        Status StatusToRefresh = OrdersPageStatus;

        int CountNow = GetTotalOrdersOf(StatusToRefresh);

        //Nothing arrived or left since the page was loaded.
        if (CountNow == OrdersPageLastCount)
        {
            yield break;
        }

        IsSyncingOrdersPage = true;

        try
        {
            int StationeryID = Script1.StationeryInfoObject.StationeryID;

            bool Success = false;
            OrderSummary[] FetchedOrders = null;

            //The orders are copied inside this callback, because it runs in the same moment the download finishes.
            //Later, another download ( e.g. the user clicking a different status ) could already have replaced ConfirmedOrders.
            System.Action<bool> OnFetched = Result =>
            {
                Success = Result;

                if (Result)
                {
                    FetchedOrders = Scene2BackendScript.ConfirmedOrders.Orders;
                }
            };

            switch (StatusToRefresh)
            {
                case Status.Pending:
                    yield return Scene2BackendScript.GetPendingOrders(StationeryID, OnFetched);
                    break;

                case Status.Printed:
                    yield return Scene2BackendScript.GetCompletedOrders(StationeryID, OnFetched);
                    break;

                case Status.Collected:
                    yield return Scene2BackendScript.GetCollectedOrders(StationeryID, OnFetched);
                    break;

                case Status.Failed:
                    yield return Scene2BackendScript.GetFailedOrders(StationeryID, OnFetched);
                    break;

                case Status.Archived:
                    yield return Scene2BackendScript.GetArchivedOrders(StationeryID, OnFetched);
                    break;
            }

            //A failed download is simply tried again at the next refresh ( the count still differs ). No message is shown, or it would pop up every 5 seconds.
            if (!Success || FetchedOrders == null)
            {
                yield break;
            }

            //A lot can happen while waiting for the server. If the page is not the same anymore, the result is thrown away.
            if
            (
                !OrdersPageShowsStatusList ||
                OrdersPageStatus != StatusToRefresh ||
                !OrderStatusManagerScript.IsOrdersPageOpen() ||
                OrderStatusManagerScript.IsBusy ||
                Scene2BackendScript.CheckFor_OngoingTransaction
            )
            {
                yield break;
            }

            OrderStatusManagerScript.SyncOrderPanels(FetchedOrders);

            OrdersPageLastCount = CountNow;
        }
        finally
        {
            IsSyncingOrdersPage = false;
        }
    }







    //================================================
    //Search by OrderID / UserID functionality.
    //================================================

    //This is to switch between SearchByOrder <-> SearchByUser.
    public void SwitchIDToSearchBy()
    {
        //The IDToSearchByEnum takes on the value chosen by the user in IDSwitchDropdown in HomePage.
        IDToSearchByEnum = (IDToSearchBy)IDSwitchDropdown.value;

        //Debug.Log("Switched to = " + IDToSearchByEnum.ToString());
    }

    //This function is called when a user clicks on the 'Search' / 'Magnifying glass' button.
    public void ClickedSearchedOrdersButton()
    {
        if (SearchInputfield.text.Length <= 0)
        {
            Scene2ManagerScript.MessageText.text = "Search field cannot be empty.";
            Scene2ManagerScript.EnableMessagePanel();

            return;
        }

        StartCoroutine(ClickedSearchedOrdersButtonCoroutine());
    }
    IEnumerator ClickedSearchedOrdersButtonCoroutine()
    {
        Scene2ManagerScript.EnableInvisiblePanel();

        bool Success = false;

        if (IDToSearchByEnum == IDToSearchBy.SearchByOrderID)
        {
            yield return StartCoroutine
            (
                Scene2BackendScript.SearchByOrderIDCoroutine
                (
                    Script1.StationeryInfoObject.StationeryID,
                    int.Parse(SearchInputfield.text),
                    Result => Success = Result
                )
            );
        }
        else
        {
            yield return StartCoroutine
            (
                Scene2BackendScript.SearchByUserIDCoroutine
                (
                    Script1.StationeryInfoObject.StationeryID,
                    int.Parse(SearchInputfield.text),
                    Result => Success = Result
                )
            );
        }

        Scene2ManagerScript.DisableInvisiblePanel();

        if (!Success)
        {
            Scene2ManagerScript.DisableAllPanels();

            Scene2ManagerScript.MessageText.text = "Something went wrong, try again later.";
            Scene2ManagerScript.EnableMessagePanel();

            yield break;
        }

        //This is a case where no Order / User of chosen ID was found.
        if (Scene2BackendScript.ConfirmedOrders.Orders.Length <= 0)
        {
            //Destroy all existing panels in this case.
            OrderStatusManagerScript.DestroyAllOrderPanels();

            OrdersPageShowsStatusList = false;

            if (IDToSearchByEnum == IDToSearchBy.SearchByOrderID)
            {
                Scene2ManagerScript.MessageText.text = "No order of such OrderID found.";
                Scene2ManagerScript.EnableMessagePanel();
            }
            else
            {
                Scene2ManagerScript.MessageText.text = "No user of such UserID found.";
                Scene2ManagerScript.EnableMessagePanel();
            }

            yield break;
        }

        //This is a case where it was found.
        //The page now shows search results, not a status list, so it must not be auto-refreshed.
        OrdersPageShowsStatusList = false;

        OrderStatusManagerScript.CreateOrderStatusPanels();

        Scene2ManagerScript.DisableAllPanels();
        Scene2ManagerScript.EnableOrdersPage();
    }










    //Called by Refresh Coroutine in Scene2Backend, displays the number of working printers based on their ability to print.
    public void UpdateNumberOfWorkingPrinters()
    {
        int WorkingPrinters = 0;

        foreach (PrinterWorker Worker in PrintManagerScript.Workers)
        {
            if
            (
                Worker != null &&
                Worker.WorkedLastTime
            )
            {
                WorkingPrinters++;
            }
        }


        TotalWorkingPrinters.text =
            "Working printers : " +
            WorkingPrinters;
    }

    //This displays 'No Printers connected' if 0 printers are selected.
    public void UpdateNumberOfConnectedPrinters()
    {
        if (Script1.SelectedPrinters.Count <= 0)
        {
            NoPrintersConnected.SetActive(true);
        }
        else
        {
            NoPrintersConnected.SetActive(false);
        }

        TotalConnectedPrinters.text = "Connected printers = " + Script1.SelectedPrinters.Count;
    }

    //This function checks if any printer has less than 10% of PagesLeft in the tray, if yes, it shows 
    //an exclamation mark in the Queue button.
    public void Check_PrintersFor_PagesLeft()
    {
        foreach (PrinterWorker Worker in PrintManagerScript.Workers)
        {
            //Refreshing PagesLeft_Indicator of the printer after every refresh.
            Worker.Update_PagesLeftIndicator();

            if (Worker.Printer.PagesLeft_IndicatorEnum == Printer.PagesLeft_Indicator.Caution)
            {
                Exclamation_ForPagesLeft.SetActive(true);

                //Call the PopUp creation here.

                return;
            }
        }

        //Exclamation_ForPagesLeft.SetActive(false);
    }









    //No longer using this -
    /*
    //Dropdown button of PrinterStatus panel.
    public void ClickedPrintersStatusDropdown()
    {
        Debug.Log("Clicked Printers Status Dropdown Button");
        if (PrinterStatusPanelActive)
        {
            PrinterStatusPanelActive = false;

            PrinterStatusPanelScroll.SetActive(false);

            PrinterStatusManagerScript.DestroyAllPrinterStatusPanels();
        }
        else
        {
            PrinterStatusPanelActive = true;

            PrinterStatusPanelScroll.SetActive(true);

            PrinterStatusManagerScript.CreatePrinterStatusPanels();
        }
    }
    */
}