using UnityEngine;
using TMPro;




public class SetProfileInfo : MonoBehaviour
{
    //Reference scripts =
    [SerializeField] Scene1Manager Scene1ManagerScript;
    [SerializeField] Scene1Backend Scene1BackendScript;

    [SerializeField] SelectPrinters SelectPrintersScript;





    //InputFields =
    [SerializeField] TMP_InputField StationeryNameInput;
    [SerializeField] TMP_InputField UPINumberInput;
    [SerializeField] TMP_InputField EmailInput;
    [SerializeField] TMP_InputField LocationInput;





    //Buttons in ProfilePanel =
    public void ClickedSubmitButton()
    {
        Debug.Log("1");

        //CheckProfileInfo() returns true if all fields have been filled with correct format.
        if (CheckProfileInfo())
        {
            Debug.Log("2");

            //To make sure any other input button is not clicked by the user while account is being created.
            Scene1ManagerScript.EnableInvisiblePanel();

            Debug.Log("3");

            //Account creation process =
            Scene1BackendScript.StationeryInfoWrapperObject.StationeryInfoObject.StationeryName =
                StationeryNameInput.text;

            Scene1BackendScript.StationeryInfoWrapperObject.StationeryInfoObject.StationeryLocation =
                LocationInput.text;

            Scene1BackendScript.StationeryInfoWrapperObject.StationeryInfoObject.UPINumber =
                UPINumberInput.text;

            Scene1BackendScript.StationeryInfoWrapperObject.StationeryInfoObject.Email =
                EmailInput.text;

            Debug.Log("4");

            StartCoroutine
            (
                Scene1BackendScript.SubmitStationeryInfoToServer
                (
                    (Success, ErrorMessage) =>
                    {
                        if (Success)
                        {
                            Debug.Log("5");

                            Scene1ManagerScript.DisableAllPanels();

                            Scene1ManagerScript.EnableSelectPrintersPanel();

                            Debug.Log("6");

                            Scene1ManagerScript.MessageText.text = "Account created successfully";
                            Scene1ManagerScript.EnableMessagePanel();

                            //To select a stationery's printer preference only when an account has been succesfully created.
                            GetPrinters();

                            Debug.Log("7");
                        }
                        else
                        {
                            Debug.Log("8");

                            Scene1ManagerScript.DisableAllPanels();
                            Scene1ManagerScript.EnableSetProfileInfoPanel();

                            Debug.Log("9");

                            Scene1ManagerScript.MessageText.text = ErrorMessage;
                            Scene1ManagerScript.EnableMessagePanel();
                        }
                    }
                )
            );
        }
        else
        {
            Debug.Log("10");

            Scene1ManagerScript.DisableAllPanels();
            Scene1ManagerScript.EnableSetProfileInfoPanel();

            Debug.Log("11");

            Scene1ManagerScript.EnableMessagePanel();
        }
    }


    //Check functions to check the validity of all fiels in ProfileInfo panel.
    public bool CheckProfileInfo()
    {
        if (!CheckNameLength())
        {
            Scene1ManagerScript.MessageText.text = "Name field can't be empty.";

            return false;
        }
        if (!CheckLocationLength())
        {
            Scene1ManagerScript.MessageText.text = "Location field can't be empty.";

            return false;
        }
        if (!CheckUPINumberLength())
        {
            return false;
        }
        if (!CheckEmailLength())
        {
            Scene1ManagerScript.MessageText.text = "Email field can't be empty.";

            return false;
        }
        else
        {
            return true;
        }
    }
    public bool CheckNameLength()
    {
        if (StationeryNameInput.text.Length <= 0)
        {
            return false;
        }
        else
        {
            return true;
        }
    }
    public bool CheckLocationLength()
    {
        if (LocationInput.text.Length <= 0)
        {
            return false;
        }
        else
        {
            return true;
        }
    }
    public bool CheckUPINumberLength()
    {
        if (UPINumberInput.text.Length <= 0)
        {
            Scene1ManagerScript.MessageText.text = "UPI number can't be empty.";

            return false;
        }
        if (UPINumberInput.text.Length != 10)
        {
            Scene1ManagerScript.MessageText.text = "UPI number has to be of 10 digits.";

            return false;
        }
        else
        {
            return true;
        }
    }
    public bool CheckEmailLength()
    {
        if (EmailInput.text.Length <= 0)
        {
            return false;
        }
        else
        {
            return true;
        }
    }







    //To go from ProfilePanel -> PasswordPanel
    public void ClickedPreviousPage()
    {
        Scene1ManagerScript.DisableAllPanels();
        Scene1ManagerScript.EnableSetPasswordPanel();
    }








    //To get all printers which are or have been connected to a stationery computer in the past.
    public void GetPrinters()
    {
        Debug.Log("[P1] GetPrinters() started.");

        Scene1ManagerScript.EnableInvisiblePanel();

        Debug.Log("[P2] Asking SelectPrinters for the printers... ( SelectPrintersScript is null = " + (SelectPrintersScript == null) + " )");

        SelectPrintersScript.GetConnectedPrinters
        (
            Result =>
            {
                Debug.Log("[P3] Printers answer received. Result = " + Result);

                if (Result)
                {
                    Scene1ManagerScript.DisableAllPanels();
                    Scene1ManagerScript.EnableSelectPrintersPanel();
                }

                //In case the app fails get printers =
                else
                {
                    Scene1ManagerScript.DisableAllPanels();
                    Scene1ManagerScript.EnableSelectPrintersPanel();

                    Scene1ManagerScript.MessageText.text = "Your account has been successfuly created!\nBut an error occured when we tried to retrieve printers connected to your device. Restart the app or try again later.";
                    Scene1ManagerScript.EnableMessagePanel();
                }
            }
        );
    }
}
