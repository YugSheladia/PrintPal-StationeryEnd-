//namespaces = 
using UnityEngine;
using TMPro;
using System.Collections;






//This class is used to store all the info the user has inputted in UpdateProfile page's Text Input fields.
public class UpdatedStationeryInfo
{
    public string PhoneNumber;

    public string StationeryName;
    public string StationeryLocation;

    public string UPINumber;
    public string Email;
}








public class UpdateProfile : MonoBehaviour
{
    //Script references =
    [SerializeField] ControlPanel ControlPanelScript;
    [SerializeField] ProfileMenu_Backend ProfileMenu_BackendScript;

    [SerializeField] ViewProfile ViewProfileScript;




    //UpdateProfile's UI Text fields =
    [SerializeField] TMP_InputField StationeryNameInput;
    [SerializeField] TMP_InputField StationeryLocationInput;
    [SerializeField] TMP_InputField UPINumberInput;
    [SerializeField] TMP_InputField EmailInput;




    //Instantiation of UpdateStationeryInfo object.
    UpdatedStationeryInfo UpdatedStationeryInfoObject = new UpdatedStationeryInfo();








    //This function is called by ViewProfile when a user clicks on Edit button.
    public IEnumerator UpdateProfileInfo()
    {
        bool Success = false;

        //Used to recieve all Stationery info from the server, to display it in UpdateProfile page.
        yield return (StartCoroutine(ProfileMenu_BackendScript.GetStationeryInfoFromServer(
                                                                                        Result =>
                                                                                        {
                                                                                            Success = Result;
                                                                                        }
                                                                                    )
                                                                                 ));

        if (!Success)
        {
            ControlPanelScript.DisableAllPanels();

            ControlPanelScript.MessageText.text = "Something went wrong, try again later.";
            ControlPanelScript.EnableMessagePanel();

            ControlPanelScript.EnableProfileMenuPanel();

            yield break;
        }

        UpdateUI();

        ControlPanelScript.DisableAllPanels();
        ControlPanelScript.EnableUpdateProfilePanel();
    }
    
    //This functions is called by UpdateProfileInfo() to Update UI Textfields of UpdateProfile page.
    public void UpdateUI()
    {
        StationeryNameInput.text        = Script1.StationeryInfoObject.StationeryName;
        StationeryLocationInput.text    = Script1.StationeryInfoObject.StationeryLocation;

        UPINumberInput.text             = Script1.StationeryInfoObject.UPINumber;
        EmailInput.text                 = Script1.StationeryInfoObject.Email;
    }









    //============================
    //Button functions =
    //============================


    //This function is called when a user clicks on Submit button.
    public void ClickedSubmitButton()
    {
        ControlPanelScript.EnableInvisiblePanel();

        UpdatedStationeryInfoObject.PhoneNumber         = Script1.StationeryInfoObject.PhoneNumber;

        UpdatedStationeryInfoObject.StationeryName      = StationeryNameInput.text;
        UpdatedStationeryInfoObject.StationeryLocation  = StationeryLocationInput.text;
        UpdatedStationeryInfoObject.UPINumber           = UPINumberInput.text;
        UpdatedStationeryInfoObject.Email               = EmailInput.text;

        //This is to actually update the Stationery info in the server.
        StartCoroutine(UpdateInfoInServer());
    }
    public IEnumerator UpdateInfoInServer()
    {
        bool Success = false;

        yield return StartCoroutine
                     (
                        ProfileMenu_BackendScript.UpdateStationeryInfoInServer
                        (
                            UpdatedStationeryInfoObject, Result =>
                            {
                                Success = Result;
                            }
                        )
                     );

        if (!Success)
        {
            ControlPanelScript.DisableAllPanels();

            ControlPanelScript.MessageText.text = "Something went wrong, try again later.";
            ControlPanelScript.EnableMessagePanel();

            ControlPanelScript.EnableUpdateProfilePanel();

            yield break;
        }

        ViewProfileScript.UpdateUI();

        ControlPanelScript.DisableAllPanels();

        ControlPanelScript.MessageText.text = "Profile info updated successfully.";
        ControlPanelScript.EnableMessagePanel();

        ControlPanelScript.EnableViewProfileInfoPanel();
    }




    //IT is used to go from UpdateProfile page -> ViewProfile page.
    public void ClickedPreviousPageButton()
    {
        ControlPanelScript.DisableAllPanels();
        ControlPanelScript.EnableViewProfileInfoPanel();
    }
}
