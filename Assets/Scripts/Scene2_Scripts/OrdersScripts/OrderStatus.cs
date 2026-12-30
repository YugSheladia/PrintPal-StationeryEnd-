//namespaces =
using TMPro;
using UnityEngine;





public class OrderStatus : MonoBehaviour
{
    //Script references =
    Scene2Manager Scene2ManagerScript;
    Scene2Backend Scene2BackendScript;
    OrderStatusManager OrderStatusManagerScript;




    //=============================
    [Header("Prefabs")]
    //=============================

    //Prefabs for =
    //1. PrintBlls ( Bills of each Print of an Order ).
    //2. Print_FinalBill 
    //3. OrderStatusInfo ( contains the PrintBills & Print_FinalBill ).
    [SerializeField] GameObject OrderStatusInfoPrefab;
    [SerializeField] GameObject PrintBillPrefab;
    [SerializeField] GameObject Print_FinalBillPrefab;




    //=================
    [Header("UI")]
    //=================

    //Name of the Customer.
    [SerializeField] TMP_Text Username;

    //Time at which the order was recieved.
    [SerializeField] TMP_Text StatusTimeStampText;

    //OrderID & OTP.
    [SerializeField] TMP_Text OrderIDText;
    [SerializeField] TMP_Text OrderOTP;


    //Depending upon the status of the Order, one of these panels will be activated.
    //This is done as the positioning of buttons, and which buttons are available to use, change on the basis of the status of the order.
    [SerializeField] GameObject ArchivePanel;
    [SerializeField] GameObject PendingPanel;
    [SerializeField] GameObject CompletedPanel;
    [SerializeField] GameObject CollectedPanel;
    [SerializeField] GameObject FailedPanel;



    //This changes based on the status of the order as well.
    //e.g. Red for Pending, Yellow for Printed, etc.
    [SerializeField] TMP_Text StatusBoxText;



    //This is the bool which we update when a user Selects / Unselects an order in OrderStatusManager.
    public bool IsSelected = false;

    //These are the images to display weather an order is currently selected or not.
    [SerializeField] GameObject Selected_Panel;
    [SerializeField] GameObject Unselected_Panel;






    //This is a reference to the OrderStatusInfo object itself, which contains everything mentioned above.
    GameObject OrderStatusInfoObject;











    //============
    //Enums
    //============

    enum OrderStatusEnum
    {
        Pending,
        Completed,
        Collected,
        Failed
    }
    OrderStatusEnum orderStatusEnum;

    enum ArchiveStatusEnum
    {
        Unarchived,
        Archived
    }
    ArchiveStatusEnum archiveStatusEnum;












    //Setting the required scripts after instantiating OrderStatus object.
    public void SetRequiredScripts(
                                    Scene2Manager Scene2ManagerScript,
                                    Scene2Backend Scene2BackendScript,
                                    OrderStatusManager OrderStatusManagerScript
                                  )
    {
        this.Scene2ManagerScript = Scene2ManagerScript;
        this.Scene2BackendScript = Scene2BackendScript;
        this.OrderStatusManagerScript = OrderStatusManagerScript;
    }







    //OrderSummary is The object which contains all information about an order.
    public OrderSummary Order;
    public void SetOrder(OrderSummary Order)
    {
        this.Order = Order;

        UpdateUI();
    }
    public void UpdateUI()
    {
        orderStatusEnum = (OrderStatusEnum)Order.Status;
        archiveStatusEnum = (ArchiveStatusEnum)Order.ArchivedByStationery;


        //Changing OrderStatus panel on the basis of it's status =
        switch (orderStatusEnum)
        {
            case OrderStatusEnum.Pending:

                DisableAllPanels();
                EnablePendingPanel();

                StatusBoxText.text = "Pending";
                StatusBoxText.color = new Color32(192, 167, 46, 255);

                StatusTimeStampText.text = "Order Created at " + Order.CreatedAt;

                break;

            case OrderStatusEnum.Completed:

                DisableAllPanels();
                EnableCompletedPanel();

                StatusBoxText.text = "Printed";
                StatusBoxText.color = new Color32(171, 238, 170, 255);

                StatusTimeStampText.text = "Order Completed at " + Order.CompletedAt;

                break;

            case OrderStatusEnum.Collected:

                DisableAllPanels();
                EnableCollectedPanel();

                StatusBoxText.text = "Collected";
                StatusBoxText.color = new Color32(63, 120, 61, 255);

                StatusTimeStampText.text = "Order Collected at " + Order.CollectedAt;

                break;

            case OrderStatusEnum.Failed:

                DisableAllPanels();
                EnableFailedPanel();

                StatusBoxText.text = "Failed";
                StatusBoxText.color = new Color32(130, 19, 19, 255);

                StatusTimeStampText.text = "Order Failed at " + Order.FailedAt;

                break;

            default:

                DisableAllPanels();

                Debug.Log("Invalid Order Status");
                StatusTimeStampText.text = "?";

                break;
        }


        //Changing OrderStatus panel on the basis of it's archival status =
        switch (archiveStatusEnum)
        {
            case ArchiveStatusEnum.Unarchived:
                break;

            case ArchiveStatusEnum.Archived:
                DisableAllPanels();
                EnableArchivePanel();

                StatusBoxText.text = "Archived";
                StatusBoxText.color = new Color32(255, 255, 255, 255);

                break;
        }


        //Other vital information =
        Username.text = Order.Username;

        //Debug.Log("==============");
        //Debug.Log("Username = " + Order.Username);

        OrderIDText.text = Order.OrderID.ToString();
        OrderOTP.text = Order.OrderOTP.ToString();
    }






    //This is the function which is called when user clicks on 'View Details' inside OrderStatus panel.
    public void ClickedOrderStatusPanel()
    {
        if (Order == null)
        {
            Debug.LogError("Could not find OrderSummary Object.");
            return;
        }

        CreateOrderStatusInfo();

        //This is to turn off OrderStatusManager panel.
        OrderStatusManagerScript.OrdersStatusManagerPanel.SetActive(false);
    }

    //This is called by ClickedOrderStatusPanel().
    //It creates all Bills.
    private void CreateOrderStatusInfo()
    {
        //Instantiation of OrderStatusInfo object.
        //OrderStatusInfo contains = Bills (s) + FinalBill.
        OrderStatusInfoObject = Instantiate(
                                                    OrderStatusInfoPrefab,
                                                    OrderStatusManagerScript.transform,
                                                    false
                                                  );

        OrderStatusInfo OrderStatusInfoScript =
            OrderStatusInfoObject.GetComponent<OrderStatusInfo>();

        //Providing reference to the required scripts.
        OrderStatusInfoScript.SetScene2ManagerScript(Scene2ManagerScript);

        //Providing reference to this OrderStatusManager panel itself.
        OrderStatusInfoScript.SetOrdersStatusPanel(OrderStatusManagerScript.OrdersStatusManagerPanel);

        //This is to obtain the reference of the OrderStatusInfoListParent ( which is a child of OrderStatusInfo ).
        //This object will act as a parent to all Bills as well as the FinalBill.
        OrderStatusInfoListParentScript Parent =
            OrderStatusInfoObject.GetComponentInChildren<OrderStatusInfoListParentScript>();

        if (Parent == null)
        {
            Debug.LogError("OrderStatusInfoListParentScript not found.");
            return;
        }

        Transform BillParent = Parent.transform;

        foreach (PrintDetails Print in Order.Prints)
        {
            GameObject BillObject = Instantiate(
                                                    PrintBillPrefab,
                                                    BillParent,
                                                    false
                                               );

            PrintBill BillScript = BillObject.GetComponent<PrintBill>();

            BillScript.SetBillDetailsInBillScript(Print);
        }

        CreateFinalBill(BillParent);
    }

    //Called By CreateOrderStatusInfo() for final bill creation.
    private void CreateFinalBill(Transform BillParent)
    {
        GameObject FinalBillObject = Instantiate(Print_FinalBillPrefab, BillParent, false);

        Print_FinalBill FinalBillScript = FinalBillObject.GetComponent<Print_FinalBill>();

        FinalBillScript.SetFinalBillAmount(
                                            Order.FinalAmount,
                                            Order.OrderID,
                                            Order.OrderOTP
                                          );
    }






    //These are functions to mark a specific Order as Pending / Completed / Collected / Failed / Arhived / Unarchived.
    //All of them go through OrderStatusManager.ApplyAction(), the same code which is used for many selected orders,
    //so a single order and a bulk change behave the same way.
    //( An archived order is unarchived first, and only then given the new status. )
    //The order is unselected only once it has really been changed, so if something fails, it stays selected.
    public void ClickedMarkAsPending()
    {
        ApplyActionToThisOrder(OrderStatusManager.OrderAction.Pending);
    }
    public void ClickedMarkAsPrinted()
    {
        ApplyActionToThisOrder(OrderStatusManager.OrderAction.Printed);
    }
    public void ClickedMarkAsCollected()
    {
        ApplyActionToThisOrder(OrderStatusManager.OrderAction.Collected);
    }
    public void ClickedMarkAsFailed()
    {
        if (Order == null)
        {
            Debug.Log("Order is absent inside OrderStatus script.");
            return;
        }

        Scene2ManagerScript.EnableInvisiblePanel();

        //Stops the order locally ( removes it from the printer queues and from ProcessingOrders ).
        if (PrintManager.Instance != null)
        {
            PrintManager.Instance.CancelOrder(Order.OrderID);
        }

        if (archiveStatusEnum == ArchiveStatusEnum.Archived)
        {
            Scene2BackendScript.SetOrderAsUnarchived(Order.OrderID, this.gameObject);
        }

        Scene2BackendScript.SetOrderAsFailed(Order.OrderID, this.gameObject);
    }
    public void ClickedArchiveOrderButton()
    {
        ApplyActionToThisOrder(OrderStatusManager.OrderAction.Archived);
    }
    public void ClickedUnarchiveOrderButton()
    {
        ApplyActionToThisOrder(OrderStatusManager.OrderAction.Unarchived);
    }

    private void ApplyActionToThisOrder(OrderStatusManager.OrderAction Action)
    {
        if (Order == null)
        {
            Debug.Log("Order is absent inside OrderStatus script.");
            return;
        }

        OrderStatusManagerScript.ApplyAction(
                                                new System.Collections.Generic.List<OrderStatus> { this },
                                                Action,
                                                false
                                            );
    }


    //True if this order is currently archived.
    public bool IsArchived
    {
        get { return Order != null && archiveStatusEnum == ArchiveStatusEnum.Archived; }
    }

    //Called by OrderStatusManager after the server confirmed that this order was unarchived,
    //but a later step ( e.g. marking it Pending ) did not work. Keeps this panel in line with the server.
    public void MarkedAsUnarchivedLocally()
    {
        Order.ArchivedByStationery = 0;

        UpdateUI();
    }




    //==================================================================================================
    //These panels are made as the UI differs depending upon the state of the Order.
    //As in the placement of Mark as Pending / Printed / Collected buttons differ from state to state.
    //==================================================================================================

    public void DisableAllPanels()
    {
        DisableArchivePanel();
        DisablePendingPanel();
        DisableCompletedPanel();
        DisableCollectedPanel();
        DisableFailedPanel();
    }


    public void EnableArchivePanel()
    {
        ArchivePanel.SetActive(true);
    }
    public void DisableArchivePanel()
    {
        ArchivePanel.SetActive(false);
    }
    public void EnablePendingPanel()
    {
        PendingPanel.SetActive(true);
    }
    public void DisablePendingPanel()
    {
        PendingPanel.SetActive(false);
    }
    public void EnableCompletedPanel()
    {
        CompletedPanel.SetActive(true);
    }
    public void DisableCompletedPanel()
    {
        CompletedPanel.SetActive(false);
    }
    public void EnableCollectedPanel()
    {
        CollectedPanel.SetActive(true);
    }
    public void DisableCollectedPanel()
    {
        CollectedPanel.SetActive(false);
    }
    public void EnableFailedPanel()
    {
        FailedPanel.SetActive(true);
    }
    public void DisableFailedPanel()
    {
        FailedPanel.SetActive(false);
    }








    //This button is used to open PDFs of all prints of an order.
    public void ClickedOpenButton()
    {
        StartCoroutine
        (
            Scene2BackendScript.Coroutine_DownloadAllPDFs
            (
                Order,
                Success =>
                {
                    if (!Success)
                    {
                        Scene2ManagerScript.MessageText.text =
                            "PrintPal couldn't open a PDF, try again later.";

                        Scene2ManagerScript.EnableMessagePanel();
                        Scene2ManagerScript.DisableInvisiblePanel();

                        return;
                    }

                    foreach (PrintDetails Print in Order.Prints)
                    {
                        Application.OpenURL
                        (
                            "file://" + Print.LocalPDFPath
                        );
                    }
                }
            )
        );
    }



    //This is to manually print an Order.
    //This is where we begin when we restructure the printing architecture.
    public void ClickedPrintButton()
    {
        Debug.Log("Clicked Print Button.");

        //Scene2ManagerScript.EnableInvisiblePanel();

        //Replacing this =
        //Scene2BackendScript.StartPrintJob(Order);

        //With this =
        StartCoroutine(Scene2BackendScript.ProcessOrder(Order));
    }







    //This is the function to call when a user Selects / Unselects an order ( the Select button on the panel ).
    public void Clicked_SelectOrder()
    {
        //Ignored while orders are being changed, as the panels are about to disappear.
        if (OrderStatusManagerScript != null && OrderStatusManagerScript.IsBusy)
        {
            return;
        }

        SetSelected(!IsSelected);

        //Updating total number of selected orders in OrderStatusManager script.
        OrderStatusManagerScript.UpdateUI();
    }


    //Sets the selection to a specific value ( instead of toggling ), and updates the images.
    //This does NOT refresh OrderStatusManager - the caller does that, so Select All only refreshes once.
    public void SetSelected(bool Value)
    {
        IsSelected = Value;

        if (Order != null)
        {
            //Debug.Log("Order ID " + Order.OrderID + (IsSelected ? " Selected" : " Unselected"));
        }

        Selected_Panel.SetActive(IsSelected);
        Unselected_Panel.SetActive(!IsSelected);
    }
}