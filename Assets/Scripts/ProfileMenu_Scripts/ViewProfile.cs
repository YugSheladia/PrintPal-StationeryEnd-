//namespaces =
using UnityEngine;
using TMPro;
using System.Collections;

public class ViewProfile : MonoBehaviour
{
    //Script references =
    [SerializeField] ControlPanel ControlPanelScript;
    [SerializeField] ProfileMenu_Backend ProfileMenu_BackendScript;

    [SerializeField] UpdateProfile UpdateProfileScript;



    //UI texts =
    [SerializeField] TMP_Text StationeryNameText;
    [SerializeField] TMP_Text StationeryLocationText;
    [SerializeField] TMP_Text StationeryIDText;
    [SerializeField] TMP_Text PhoneNumberText;
    [SerializeField] TMP_Text EmailText;




    //This is called by ProfileMenu page when a user clicks on "View Profile Info" button.
    public IEnumerator UpdateProfileInfo()
    {
        bool Success = false;

        //This is used to retrieve all Stationery info from server, to display in ViewProfile page.
        yield return (StartCoroutine(ProfileMenu_BackendScript.GetStationeryInfoFromServer(
                                                                                        Result =>
                                                                                        {
                                                                                            Success = Result;
                                                                                        }
                                                                                    )
                                                                                 ));

        if(!Success)
        {
            ControlPanelScript.DisableAllPanels();

            ControlPanelScript.MessageText.text = "Something went wrong, try again later.";
            ControlPanelScript.EnableMessagePanel();

            ControlPanelScript.EnableProfileMenuPanel();

            yield break;
        }

        UpdateUI();

        ControlPanelScript.DisableAllPanels();
        ControlPanelScript.EnableViewProfileInfoPanel();
    }

    //This is called by UpdateProfileInfo to Update the ViewProfile page's UI.
    public void UpdateUI()
    {
        StationeryNameText.text     = Script1.StationeryInfoObject.StationeryName;
        StationeryLocationText.text = Script1.StationeryInfoObject.StationeryLocation;

        StationeryIDText.text   = Script1.StationeryInfoObject.StationeryID.ToString();
        PhoneNumberText.text    = Script1.StationeryInfoObject.PhoneNumber;
        EmailText.text          = Script1.StationeryInfoObject.Email;
    }









    //==========================
    //Button functions =
    //==========================


    //This is called when a user clicks on "Edit" button.
    public void ClickedEditButton()
    {
        ControlPanelScript.EnableInvisiblePanel();

        ControlPanelScript.EnableUpdateProfilePanel();

        //
        StartCoroutine(UpdateProfileScript.UpdateProfileInfo());
    }





    //This is to go from ViewProfile page -> ProfileMenu page.
    public void ClickedPreviousPageButton()
    {
        ControlPanelScript.DisableAllPanels();
        ControlPanelScript.EnableProfileMenuPanel();
    }
}
