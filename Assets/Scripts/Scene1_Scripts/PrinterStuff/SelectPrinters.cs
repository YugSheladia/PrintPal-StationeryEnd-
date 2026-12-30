//namespaces = 
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Scene1Backend;







public class SelectPrinters : MonoBehaviour
{
    //Reference scripts =
    [SerializeField] Scene1Manager Scene1ManagerScript;
    [SerializeField] Scene1Backend Scene1BackendScript;






    //Printer Panel prefab =
    [SerializeField] GameObject PrinterPanelPrefab;

    //A parent to hold all printer panels =
    [SerializeField] GameObject PrinterPanelsParent;

    //A list to store preffered printers.
    public List<PrinterPanel> PrinterList = new();






    //Get all connected printers and their information =
    public void GetConnectedPrinters(System.Action<bool> OnComplete)
    {
        //To empty PrinterPanelsParent before the process begins.
        foreach (Transform child in PrinterPanelsParent.transform)
        {
            Destroy(child.gameObject);
        }

        //To clear the PrinterList before the process begins.
        PrinterList.Clear();


        //To call the GetPrinters coroutine =
        StartCoroutine
        (
            Scene1BackendScript.GetPrinters
            (
                (printers) =>
                {
                    if (printers == null)
                    {
                        Debug.LogError
                        (
                            "Failed to retrieve printers."
                        );

                        OnComplete?.Invoke(false);
                        return;
                    }

                    foreach (PrinterInfo printerInfo in printers)
                    {
                        Debug.Log($"Name    : {printerInfo.name}");
                        Debug.Log("------------------------------");

                        Printer printer = new Printer()
                        {
                            Name = printerInfo.name,

                            IsSelected = false,

                            //IsOnline = true as this status is not decided by the server, but instead by the printer's actual activity.
                            IsOnline = true,

                            //IsBusy = false as this status is not decided byt the server, but instead by the printer's actual activity.
                            IsBusy = false,


                            //new =
                            SupportsColorPrinting = printerInfo.supportsColorPrinting,
                            SupportsDoubleSidedPrinting = printerInfo.supportsDoubleSidedPrinting,

                            PPM = printerInfo.PPM,

                            //This status isn't used yet, and hence it kept false by default.
                            AutomaticPrinting = false,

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







    //Creating Printer panel =
    void CreatePrinterPanel(Printer printer)
    {
        GameObject panelObject = Instantiate
        (
            PrinterPanelPrefab,
            PrinterPanelsParent.transform
        );

        PrinterPanel panel = panelObject.GetComponent<PrinterPanel>();

        panel.SetRequiredScripts(Scene1ManagerScript);
        panel.SetPrinter(printer);

        PrinterList.Add(panel);
    }







    //To proceed and save printer preference.
    public void ClickedProceed()
    {
        //To make sure any other input button is not clicked by the user while printer preference is being saved.
        Scene1ManagerScript.EnableInvisiblePanel();

        



        //Converting each PrinterPanel object -> Printer object =
        List<Printer> SelectedPrinters = new();

        foreach (PrinterPanel Panel in PrinterList)
        {
            if (Panel.Printer != null && Panel.Printer.IsSelected)
            {
                SelectedPrinters.Add(Panel.Printer);
            }
        }


        if (SelectedPrinters.Count <= 0)
        {
            Scene1ManagerScript.DisableInvisiblePanel();

            Scene1ManagerScript.MessageText.text = "No Printers have been selected!";
            Scene1ManagerScript.EnableMessagePanel();

            return;
        }


        //Printer preference saving process =
        Scene1BackendScript.SaveApprovedPrinters
        (
            SelectedPrinters,
            Success =>
            {
                if (!Success)
                {
                    Scene1ManagerScript.DisableInvisiblePanel();

                    Scene1ManagerScript.MessageText.text = "Failed to save approved printers\nRestart the app and try again later.";
                    Scene1ManagerScript.EnableMessagePanel();

                    return;
                }

                //Calling this function to get the StationeryPrinterID of the new saved printers.
                StartCoroutine(GetPrinterInfo_AfterSavingIt());
            }
        );
    }


    //It is important to call this Coroutine as we need all printer's StationeryPrinterID after we upate the printer list in Scene5.
    IEnumerator GetPrinterInfo_AfterSavingIt()
    {
        bool Success = false;

        yield return StartCoroutine(Scene1BackendScript.GetApprovedPrintersFromServer(Script1.StationeryInfoObject.StationeryID, Result => Success = Result));

        if (!Success)
        {
            Scene1ManagerScript.DisableInvisiblePanel();

            Scene1ManagerScript.MessageText.text = "Couldn't get Printer Info after saving it.";
            Scene1ManagerScript.EnableMessagePanel();

            yield break;
        }

        //Script1.PrintAllPrinterDetails();

        Scene1ManagerScript.MessageText.text = "Printer selection has been succesfully updated.";
        Scene1ManagerScript.EnableMessagePanel();

        SceneManager.LoadScene("Scene2_HomePage");
    }








    //Clicked Skip for now -
    public void ClickedSkipForNowButton()
    {
        SceneManager.LoadScene("Scene2_HomePage");
    }
}