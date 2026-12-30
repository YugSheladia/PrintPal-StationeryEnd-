//namespaces = 
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;



//A class used to store Email & Password, which is then submitted to the server for validating login request.
public class LoginInfo
{
    public string PhoneNumber;
    public string Password;
}




public class Login : MonoBehaviour
{
    //Script references = 
    [SerializeField] Scene1Manager Scene1ManagerScript;
    [SerializeField] Scene1Backend Scene1BackendScript;

    [SerializeField] SelectPrinters SelectPrintersScript;




    //Inputfield references =
    [SerializeField] TMP_InputField PhoneNumberInput;
    [SerializeField] TMP_InputField PasswordInput;







    //Buttons in LoginPanel = 
    public void ClickedSubmitbutton()
    {
        //CheckLoginInfo() returns true only if LoginInfo ic correct.
        if (CheckLoginInfo())
        {
            //To make sure any other input button is not clicked by the user while login info is being validated.
            Scene1ManagerScript.EnableInvisiblePanel();



            //Login info validation process =
            LoginInfo LoginInfoObject = new LoginInfo();

            LoginInfoObject.PhoneNumber = PhoneNumberInput.text;
            LoginInfoObject.Password = PasswordInput.text;

            StartCoroutine
            (
                Scene1BackendScript.SubmitLoginInfoToServer
                (
                    LoginInfoObject,

                    (Success, ErrorMessage) =>
                    {
                        if (Success)
                        {
                            SceneManager.LoadScene("Scene2_HomePage");
                        }
                        else
                        {
                            Scene1ManagerScript.DisableAllPanels();
                            Scene1ManagerScript.EnableLoginPanel();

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
            Scene1ManagerScript.EnableLoginPanel();

            Scene1ManagerScript.EnableMessagePanel();
        }
    }
    public void ClickedCreateNewAccount()
    {
        Scene1ManagerScript.DisableAllPanels();
        Scene1ManagerScript.EnableSetPhoneNumberPanel();
    }







    //To check if LoginInfo is correct, CheckLoginInfo() calls
    //CheckPhoneNumberLength() = To check Phone number is of 10 digits.
    //&
    //CheckPasswordLength() = To check if Password field is not empty.
    public bool CheckLoginInfo()
    {
        if(!CheckPhoneNumberLength())
        {
            return false;
        }
        if(!CheckPasswordLength())
        {
            return false;
        }

        return true;
    }
    public bool CheckPhoneNumberLength()
    {
        if(PhoneNumberInput.text.Length <= 0)
        {
            Scene1ManagerScript.MessageText.text = "Phone number field can't be empty.";

            return false;

        }
        if(PhoneNumberInput.text.Length != 10)
        {
            Scene1ManagerScript.MessageText.text = "Phone number has to be of 10 digits.";

            return false;

        }

        return true;
    }
    public bool CheckPasswordLength()
    {
        if (PasswordInput.text.Length <= 0)
        {
            Scene1ManagerScript.MessageText.text = "Password field can't be empty.";

            return false;
        }

        return true;
    }
}
