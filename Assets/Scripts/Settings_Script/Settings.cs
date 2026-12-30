//namespaces =
using UnityEngine;






public class Settings : MonoBehaviour
{
    //Script references =
    [SerializeField] ControlPanel ControlPanelScript;
    [SerializeField] Settings_Backend Settings_BackendScript;

    [SerializeField] ViewPrinters ViewPrintersScript;
    [SerializeField] UpdatePrinters UpdatePrintersScript;

    [SerializeField] PrintPrices PrintPricesScript;





    //==============================
    //Button functions =
    //==============================
    
    //To view previously selected printers.
    public void ClickedViewSelectedPrinters()
    {
        //To prevent user from pressing any button while the below process is occuring.
        ControlPanelScript.EnableInvisiblePanel();

        //This coroutine gets the selected printers from the server's database, and saves it inside Script1.
        StartCoroutine
        (
            Settings_BackendScript.GetApprovedPrintersFromServer
            (
                Script1.StationeryInfoObject.StationeryID,
                Result =>
                {
                    ControlPanelScript.DisableInvisiblePanel();

                    if (!Result)
                    {
                        ControlPanelScript.DisableAllPanels();
                        //ControlPanelScript.EnableMessagePanel();

                        return;
                    }

                    if (Script1.SelectedPrinters.Count <= 0)
                    {
                        ControlPanelScript.DisableAllPanels();
                        ControlPanelScript.EnableSettingsPanel();

                        ControlPanelScript.MessageText.text = "No printers have been selected\n Click on Select new printers in Settings.";
                        ControlPanelScript.EnableMessagePanel();

                        return;
                    }


                    ViewPrintersScript.CreatePrinterPanels();

                    ControlPanelScript.DisableAllPanels();
                    ControlPanelScript.EnableViewPrintersPanel();

                    ControlPanelScript.MessageText.text = "Total printers currently in use : " + Script1.SelectedPrinters.Count;
                    ControlPanelScript.EnableMessagePanel();
                }
            )
        );
    }





    //To update printer selection.
    public void ClickedUpdatePrinters()
    {
        ControlPanelScript.EnableInvisiblePanel();
        ControlPanelScript.EnableUpdatePrintersPanel();

        GetPrinters();
    }

    //ClickedUpdatePrinters() -> GetPrinters() -> UpdatePrintersScript.GetConnectedPrinters()
    public void GetPrinters()
    {
        //This retrieves all the printers which have been stored in the computer's history.
        UpdatePrintersScript.GetConnectedPrinters
        (
            Result =>
            {
                if (Result)
                {
                    ControlPanelScript.DisableAllPanels();

                    ControlPanelScript.EnableUpdatePrintersPanel();
                }
                else
                {
                    ControlPanelScript.DisableAllPanels();

                    ControlPanelScript.EnableSettingsPanel();
                }
            }
        );
    }





    //Clicked Print prices button.
    public void ClickedPrintPrices()
    {
        ControlPanelScript.EnableInvisiblePanel();

        //This function retrives the stationery's print prices.
        PrintPricesScript.Retrieve_Prices();
    }
}
