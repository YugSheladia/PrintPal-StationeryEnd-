//namespaces =
using System.Collections;
using System.Collections.Generic;
using UnityEngine;




//This is a reference to Scene1Backend, probably used for retrieving all printers saved in a computer's history of printers.
using static Scene1Backend;






public class UpdatePrinters : MonoBehaviour
{
    //Script references =
    [SerializeField] ControlPanel ControlPanelScript;
    [SerializeField] Settings_Backend Settings_BackendScript;




    //This is the prefab used to instantiate printer panels.
    [SerializeField] GameObject PrinterPanelPrefab;

    //This objects acts as a parent to all Printer panels.
    [SerializeField] GameObject PrinterPanelsParent;




    //A list to save all retrieved printer's Panel.
    public List<PrinterPanel> PrinterList = new();







    //=================================================================================================
    //flow =
    //ClickedUpdatePrinters() -> GetPrinters() -> GetConnectedPrinters() -> CreatePrinterPanel().
    //=================================================================================================

    public void GetConnectedPrinters(System.Action<bool> OnComplete)
    {
        //Deleting aldready exisitng Printer panels inside PrinterPanelsParnet to cleanup before producing them again.
        foreach (Transform child in PrinterPanelsParent.transform)
        {
            Destroy(child.gameObject);
        }

        PrinterList.Clear();



        StartCoroutine
        (
            //This is to retrieve all printers which have been saved in computers's history of printers.
            Settings_BackendScript.GetPrinters
            (
                (printers) =>
                {
                    if (printers == null)
                    {
                        Debug.LogError("Failed to retrieve printers.");

                        ControlPanelScript.MessageText.text =
                            "No connected printers were found\nMake sure all printers are connected ( via USB or Bluetooth )";

                        ControlPanelScript.EnableMessagePanel();

                        OnComplete?.Invoke(false);
                        return;
                    }

                    foreach (PrinterInfo printerInfo in printers)
                    {
                        Printer printer = new Printer()
                        {
                            Name = printerInfo.name,

                            //In the beginning, all printers are assumed to be 'not selected'.
                            IsSelected = false,

                            //In the beginning, all printers are assumed to be "Online', and their further status will be decided based on their abiloty to print / not print.
                            IsOnline = true,

                            //This is assumed to be false ( until a better solution is found ).
                            IsBusy = false,

                            //This is unused.
                            AutomaticPrinting = false,


                            SupportsDoubleSidedPrinting = printerInfo.supportsDoubleSidedPrinting,
                            SupportsColorPrinting       = printerInfo.supportsColorPrinting,

                            PPM = printerInfo.PPM,


                            //Page Capacity is 100 by default.
                            PageCapacity = 100,
                            PagesLeft = 100
                        };

                        CreatePrinterPanel(printer);
                    }

                    OnComplete?.Invoke(true);
                }
            )
        );
    }

    //This function is used to create Printer panels in UpdatePrinters page.
    void CreatePrinterPanel(Printer printer)
    {
        GameObject panelObject = Instantiate
        (
            PrinterPanelPrefab,
            PrinterPanelsParent.transform
        );

        PrinterPanel panel = panelObject.GetComponent<PrinterPanel>();

        panel.SetPrinter(printer);

        //Disabling the Cross mark / Tick mark in PrinterPanel.
        panel.DisableViewPrinterPanel_Stuff();

        PrinterList.Add(panel);
    }










    //ClickProceed() -> SaveApprovedPrinters() -> GetPrinterInfo_AfterSavingIt()
    //This is used to save printer preference & settings in backend's database.
    public void ClickedProceed()
    {
        //This is to make sure no other input can be pressed while the below lines of code are being executed.
        ControlPanelScript.EnableInvisiblePanel();





        //This creates a new Printer object for each selected PrinterPanel.
        List<Printer> SelectedPrinters = new();

        foreach (PrinterPanel Panel in PrinterList)
        {
            if (Panel.Printer != null && Panel.Printer.IsSelected)
            {
                SelectedPrinters.Add(Panel.Printer);
            }
        }






        //Saving printer preference & settings inside the database.
        Settings_BackendScript.SaveApprovedPrinters
        (
            SelectedPrinters,
            Success =>
            {
                if (!Success)
                {
                    ControlPanelScript.DisableInvisiblePanel();

                    ControlPanelScript.MessageText.text = "Failed to save approved printers. Restart the app and try again.";
                    ControlPanelScript.EnableMessagePanel();

                    return;
                }

                Debug.Log("Updated the printers in database.");

                //Calling this function to get the StationeryPrinterID of the new saved printers.
                StartCoroutine(GetPrinterInfo_AfterSavingIt());
            }
        );
    }

    //It is important to call this Coroutine as we need all printer's StationeryPrinterID after we upate the printer list in Scene5.
    IEnumerator GetPrinterInfo_AfterSavingIt()
    {
        bool Success = false;

        yield return StartCoroutine(Settings_BackendScript.GetApprovedPrintersFromServer(Script1.StationeryInfoObject.StationeryID, Result => Success = Result));

        if (!Success)
        {
            ControlPanelScript.DisableInvisiblePanel();

            ControlPanelScript.MessageText.text = "Couldn't get Printer Info after saving it.";
            ControlPanelScript.EnableMessagePanel();

            yield break;
        }

        Debug.Log("Obtained the printers from the database. Hence stored the printers inside Script1.");

        ControlPanelScript.DisableAllPanels();
        ControlPanelScript.EnableSettingsPanel();

        ControlPanelScript.MessageText.text = "Printer selection has been succesfully updated.";
        ControlPanelScript.EnableMessagePanel();
    }











    //This functions is to go from UpdatePrinters page to Settings page.
    public void ClickedPreviousPage()
    {
        ControlPanelScript.DisableAllPanels();
        ControlPanelScript.EnableSettingsPanel();
    }
}