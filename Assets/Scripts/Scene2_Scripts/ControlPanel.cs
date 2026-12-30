//namespaces =
using UnityEngine;
using TMPro;
using System.Collections;
using System;
using System.Runtime.InteropServices;







public class ControlPanel : MonoBehaviour
{
    //Script references =
    [SerializeField] Scene2Manager Scene2ManagerScript;
    [SerializeField] Scene2Backend Scene2BackendScript;

    [SerializeField] HomePage HomePageScript;

    [SerializeField] PrintManager PrintManagerScript;
    [SerializeField] QueueManager QueueManagerScript;

    




    //All pages of Scene3 -
    [SerializeField] GameObject RevenuePage;
    [SerializeField] GameObject QueuePage;

    //All pages of Scene4 =
    [SerializeField] GameObject ProfileMenuPanel;
    [SerializeField] GameObject ViewProfileInfoPanel;
    [SerializeField] GameObject UpdateProfilePanel;

    //All pages of Scene5 =
    [SerializeField] private GameObject SettingsPanel;
    [SerializeField] private GameObject ViewPrintersPanel;
    [SerializeField] private GameObject UpdatePrintersPanel;
    [SerializeField] private GameObject PrintPricesPanel;



    [SerializeField] GameObject InvisiblePanel;
    [SerializeField] GameObject MessagePanel;

    [SerializeField] public TMP_Text MessageText;




    //Images, which indicate the selection of an icon in Control Panel.
    [SerializeField] public GameObject ProfileIconSelected_Image;
    [SerializeField] public GameObject SettingsIconSelected_Image;
    [SerializeField] public GameObject RevenueIconSelected_Image;
    [SerializeField] public GameObject QueueIconSelected_Image;

    //Function to disable all IconSelectedImages.
    public void DisableAll_SelectedIconImages()
    {
        ProfileIconSelected_Image.SetActive(false);
        SettingsIconSelected_Image.SetActive(false);
        RevenueIconSelected_Image.SetActive(false);
        QueueIconSelected_Image.SetActive(false);
    }






    //GameObject containing a text, which implies to the user that 0 printers have been selected.
    [SerializeField] GameObject NoPrinterHasBeenSelected;







    //To minimize the window -
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();






    private void Start()
    {
        ClickedQueueButton();
    }












    //Buttons =

    //============================
    //Control panel buttons =
    //============================

    //To go from HomePage -> ProfilePage.
    public void ClickedProfileButton()
    {
        DisableAll_SelectedIconImages();
        ProfileIconSelected_Image.SetActive(true);

        //This request helps to check if the server is online and connected to the app or not. If yes, only then we move forward.
        StartCoroutine(Scene2BackendScript.CheckServer((isOnline) =>
        {
            if (isOnline)
            {
                Debug.Log("Server is active");

                //Outdated code -
                /*
                //Check here if Automatic Printing is enabled.
                //if (Script1.AutomaticPrinting)
                //{
                //    Debug.Log("You cannot leave the Home Page while Automatic Printing is enabled.");
                //
                //    Scene2ManagerScript.MessageText.text = "You cannot leave the Home Page while Automatic Printing is enabled.";
                //    Scene2ManagerScript.EnableMessagePanel();
                //
                //    return;
                //}

                //Check here if any orders are being processed or are currently in a queue.
                //if (!PrintManager.Instance.CheckIf_AllPrinterQueues_AreEmpty()
                //    &&
                //    !PrintManager.Instance.Is_ProcessingOrders_HashSet_Empty())
                //{
                //    Debug.Log("You cannot leave the Home Page while an order is being processed.");

                //   Scene2ManagerScript.MessageText.text = "You cannot leave the Home Page while an order is being processed.";
                //    Scene2ManagerScript.EnableMessagePanel();

                //    return;
                //}

                //SceneManager.LoadScene("Scene4_UpdateProfileInfo");
                */

                DisableAllPanels();
                EnableProfileMenuPanel();
            }
            else
            {
                Debug.Log("Server is inactive");

                DisableAllPanels();

                MessageText.text = "Something went wrong, try again later.";
                EnableMessagePanel();
            }
        }));
    }

    //To go from HomePage -> SettingsPage.
    public void ClickedSettingsButton()
    {
        DisableAll_SelectedIconImages();
        SettingsIconSelected_Image.SetActive(true);

        //This request helps to check if the server is online and connected to the app or not. If yes, only then we move forward.
        StartCoroutine(Scene2BackendScript.CheckServer((isOnline) =>
        {
            if (isOnline)
            {
                Debug.Log("Server is active");

                /*
                //Check here if Automatic Printing is enabled.
                if (Script1.AutomaticPrinting)
                {
                    Debug.Log("You cannot leave the Home Page while Automatic Printing is enabled.");

                    Scene2ManagerScript.MessageText.text = "You cannot leave the Home Page while Automatic Printing is enabled.";
                    Scene2ManagerScript.EnableMessagePanel();

                    return;
                }

                //Check here if any orders are being processed or are currently in a queue.
                if (!PrintManager.Instance.CheckIf_AllPrinterQueues_AreEmpty()
                    &&
                    !PrintManager.Instance.Is_ProcessingOrders_HashSet_Empty())
                {
                    Debug.Log("You cannot leave the Home Page while an order is being processed.");

                    Scene2ManagerScript.MessageText.text = "You cannot leave the Home Page while an order is being processed.";
                    Scene2ManagerScript.EnableMessagePanel();

                    return;
                }

                SceneManager.LoadScene("Scene5_Settings");
                */

                DisableAllPanels();
                EnableSettingsPanel();
            }
            else
            {
                Debug.Log("Server is inactive");

                DisableAllPanels();

                MessageText.text = "Something went wrong, try again later.";
                EnableMessagePanel();
            }
        }));
    }




    //=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*
    //Auatomatic Printing stuff =
    //=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*=*

    //These functions are used to manually start or stop automatic printing.
    public void ClickedStopAutomaticPrinting()
    {
        Debug.Log("Clicked StopAutomaticPrinting() Button.");

        //This request helps to check if the server is online and connected to the app or not. If yes, only then we move forward.
        StartCoroutine(Scene2BackendScript.CheckServer((isOnline) =>
        {
            if (isOnline)
            {
                Debug.Log("Server is active");

                //Insert the true case here =

                //Disabling AutomaticPrinting.
                Script1.SetAutomaticPrintingValue(false);

                //Restarting HomePage.
                HomePageScript.StartHomePage();

                //Visually indicating that AutomaticPrinting is disabled.
                HomePageScript.AutomaticPrinting_ToggleOn.SetActive(false);
                HomePageScript.AutomaticPrinting_ToggleOff.SetActive(true);

                Scene2ManagerScript.MessageText.text = "Automatic Printing Disabled.";
                Scene2ManagerScript.EnableMessagePanel();
            }
            else
            {
                Debug.Log("Server is inactive");

                Scene2ManagerScript.DisableAllPanels();

                Scene2ManagerScript.MessageText.text = "Something went wrong, try again later.";
                Scene2ManagerScript.EnableMessagePanel();
            }
        }));
    }
    public void ClickedStartAutomaticPrinting()
    {
        //This request helps to check if the server is online and connected to the app or not. If yes, only then we move forward.
        StartCoroutine(Scene2BackendScript.CheckServer((isOnline) =>
        {
            if (isOnline)
            {
                //Debug.Log("Server is active");

                //Insert the true case here =

                //Debug.Log("Clicked StartAutomaticPrinting() Button.");

                //Enabling AutomaticPrinting.
                Script1.SetAutomaticPrintingValue(true);

                //Restarting HomePage.
                HomePageScript.StartHomePage();

                //Visually indicating that AutomaticPrinting is enabled.
                HomePageScript.AutomaticPrinting_ToggleOff.SetActive(false);
                HomePageScript.AutomaticPrinting_ToggleOn.SetActive(true);

                Scene2ManagerScript.MessageText.text = "Automatic Printing Enabled.";
                Scene2ManagerScript.EnableMessagePanel();
            }
            else
            {
                Debug.Log("Server is inactive");

                Scene2ManagerScript.DisableAllPanels();

                Scene2ManagerScript.MessageText.text = "Something went wrong, try again later.";
                Scene2ManagerScript.EnableMessagePanel();
            }
        }));
    }



    //Revenue page button.
    public void ClickedRevenueButton()
    {
        EnableInvisiblePanel();

        Scene2BackendScript.LoadRevenue(Script1.StationeryInfoObject.StationeryID);
    }


    //Queue button.
    public void ClickedQueueButton()
    {
        DisableAll_SelectedIconImages();
        QueueIconSelected_Image.SetActive(true);

        DisableAllPanels();
        EnableQueuePage();

        //To refresh the Queue.
        QueueManagerScript.RefreshQueuedOrders();

        //This is a case where 0 printers have been selected.
        if (Script1.SelectedPrinters.Count <= 0)
        {
            MessageText.text = "No printers have been selected\n Click on Select new printers in Settings.";
            EnableMessagePanel();

            NoPrinterHasBeenSelected.SetActive(true);

            return;
        }

        //This is the text which says - 'No printer has been selected.'.
        NoPrinterHasBeenSelected.SetActive(false);
    }










    //================
    //Panel stuff =
    //================

    public void DisableAllPanels()
    {
        DisableInvisiblePanel();

        DisableQueuePage();
        DisableRevenuePage();

        DisableProfileMenuPanel();
        DisableViewProfileInfoPanel();
        DisableUpdateProfilePanel();

        DisableSettingsPanel();
        DisableViewPrintersPanel();
        DisableUpdatePrintersPanel();
        DisablePrintPricesPanel();
    }






    //Scene 3 stuff =
    public void EnableRevenuePage()
    {
        RevenuePage.SetActive(true);
    }
    public void DisableRevenuePage()
    {
        RevenuePage.SetActive(false);
    }
    public void EnableQueuePage()
    {
        QueuePage.SetActive(true);
    }
    public void DisableQueuePage()
    {
        QueuePage.SetActive(false);
    }

    //This function is used by the QueueManager script to check if the QueueManager script is active or not.
    public bool CheckQueueManagerPage_ActiveStatus()
    {
        return QueuePage.activeSelf;
    }











    //Scene 4 stuff =
    public void EnableProfileMenuPanel()
    {
        ProfileMenuPanel.SetActive(true);
    }
    public void DisableProfileMenuPanel()
    {
        ProfileMenuPanel.SetActive(false);
    }
    public void EnableViewProfileInfoPanel()
    {
        ViewProfileInfoPanel.SetActive(true);
    }
    public void DisableViewProfileInfoPanel()
    {
        ViewProfileInfoPanel.SetActive(false);
    }
    public void EnableUpdateProfilePanel()
    {
        UpdateProfilePanel.SetActive(true);
    }
    public void DisableUpdateProfilePanel()
    {
        UpdateProfilePanel.SetActive(false);
    }













    //Scene 5 stuff =
    public void EnableSettingsPanel()
    {
        SettingsPanel.SetActive(true);
    }
    public void DisableSettingsPanel()
    {
        SettingsPanel.SetActive(false);
    }
    public void EnableViewPrintersPanel()
    {
        ViewPrintersPanel.SetActive(true);
    }
    public void DisableViewPrintersPanel()
    {
        ViewPrintersPanel.SetActive(false);
    }
    public void EnableUpdatePrintersPanel()
    {
        UpdatePrintersPanel.SetActive(true);
    }
    public void DisableUpdatePrintersPanel()
    {
        UpdatePrintersPanel.SetActive(false);
    }
    public void EnablePrintPricesPanel()
    {
        PrintPricesPanel.SetActive(true);
    }
    public void DisablePrintPricesPanel()
    {
        PrintPricesPanel.SetActive(false);
    }











    //Message Panel functions =
    private Coroutine MessagePanelCoroutine;
    public void EnableMessagePanel()
    {
        if (MessagePanelCoroutine != null)
        {
            StopCoroutine(MessagePanelCoroutine);
        }

        MessagePanel.SetActive(true);

        MessagePanelCoroutine = StartCoroutine(CoroutineMessagePanelHandler());
    }
    public void DisableMessagePanel()
    {
        if (MessagePanelCoroutine != null)
        {
            StopCoroutine(MessagePanelCoroutine);
            MessagePanelCoroutine = null;
        }

        MessagePanel.SetActive(false);
    }
    IEnumerator CoroutineMessagePanelHandler()
    {
        yield return new WaitForSeconds(5);

        MessagePanel.SetActive(false);
        MessagePanelCoroutine = null;
    }









    //Invisible Panel.
    public void EnableInvisiblePanel()
    {
        InvisiblePanel.SetActive(true);
    }
    public void DisableInvisiblePanel()
    {
        InvisiblePanel.SetActive(false);
    }






    //Close the Unity Application -
    public void ClickedCloseApplication_Button()
    {
        Application.Quit();
    }

    //Minimize the Unity Application -
    public void ClickedMinimizeWindow_Button()
    {
        ShowWindow(GetActiveWindow(), 6);
    }
}
