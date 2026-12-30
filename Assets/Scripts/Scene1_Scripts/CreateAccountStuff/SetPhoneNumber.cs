using UnityEngine;
using TMPro;



//Class used to store Stationery phone number.
public class StationeryPhoneNumber
{
    public string PhoneNumber;
}





public class SetPhoneNumber : MonoBehaviour
{
    //Script references =
    [SerializeField] Scene1Manager Scene1ManagerScript;
    [SerializeField] Scene1Backend Scene1BackendScript;



    //InputFields = 
    [SerializeField] TMP_InputField PhoneNumberInput;






    //Input button functions =
    public void ClickedSubmitButton()
    {
        //CheckPhoneNumberLength() = returns true if Phone number is of correct length.
        if (CheckPhoneNumberLength())
        {
            //To make sure any other input button is not clicked by the user while server checks if the inputed number is
            //already taken or not.
            Scene1ManagerScript.EnableInvisiblePanel();


            //Phone number status validation process = 
            StationeryPhoneNumber StationeryPhoneNumberObject = new StationeryPhoneNumber();

            StationeryPhoneNumberObject.PhoneNumber = PhoneNumberInput.text;

            StartCoroutine
            (
                Scene1BackendScript.SubmitPhoneNumberToServer
                (
                    StationeryPhoneNumberObject,

                    (Success, ErrorMessage) =>
                    {
                        if (Success)
                        {
                            Scene1ManagerScript.DisableAllPanels();
                            Scene1ManagerScript.EnableSetPasswordPanel();
                        }
                        else
                        {
                            Scene1ManagerScript.DisableAllPanels();
                            Scene1ManagerScript.EnableSetPhoneNumberPanel();

                            Scene1ManagerScript.MessageText.text = ErrorMessage;
                            Scene1ManagerScript.EnableMessagePanel();
                        }
                    }
                )
            );
        }
        else
        {
            Scene1ManagerScript.DisableAllPanels();
            Scene1ManagerScript.EnableSetPhoneNumberPanel();

            Scene1ManagerScript.EnableMessagePanel();
        }
    }

    //To go from SetPhoneNumber panel -> Login panel
    public void ClickedPreviousBUtton()
    {
        Scene1ManagerScript.DisableAllPanels();
        Scene1ManagerScript.EnableLoginPanel();
    }






    //CheckPhoneNumberLength() = To check if the Phone number is of 10 digits.
    public bool CheckPhoneNumberLength()
    {
        if(PhoneNumberInput.text.Length != 10)
        {
            Scene1ManagerScript.MessageText.text = "Phone number has to be of 10 digits.";

            return false;
        }
        else
        {
            return true;
        }
    }
}
