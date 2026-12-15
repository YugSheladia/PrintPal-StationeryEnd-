//namespaces =
using UnityEngine;
using TMPro;
using static Scene5Backend;





public class PrintPrices : MonoBehaviour
{
    //Reference to relevant scripts =
    [SerializeField] Scene5Manager Scene5ManagerScript;
    [SerializeField] Scene5Backend Scene5BackendScript;


    //UI textfields =
    [SerializeField] TMP_Text Double_Mono_Price;
    [SerializeField] TMP_Text Double_Color_Price;
    [SerializeField] TMP_Text Single_Mono_Price;
    [SerializeField] TMP_Text Single_Color_Price;


    //Default prices = 
    double Double_Mono_Price_Int    = 4.0;
    double Double_Color_Price_Int   = 10.0;
    double Single_Mono_Price_Int    = 2.0;
    double Single_Color_Price_Int   = 5.0;


    //Password -
    [SerializeField] TMP_InputField PasswordInput;


    //Making a request object which will be sent to Scene5Backend.
    PricingUpdateRequest Request;






    public void Retrieve_Prices()
    {
        Scene5BackendScript.GetPricing
        (
            Script1.StationeryInfoObject.StationeryID, 
            (received, prices) =>
            {
                if (!received)
                {
                    Scene5ManagerScript.DisableAllPanels();
                    Scene5ManagerScript.EnableSettingsPanel();

                    Scene5ManagerScript.MessageText.text = "Couldn't retrieve print prices from the server. "
                                                         + "Try again later.";

                    Scene5ManagerScript.EnableMessagePanel();

                    return;
                }

                Single_Mono_Price_Int = prices.PriceSingleSidedBW;
                Single_Color_Price_Int = prices.PriceSingleSidedColor;
                Double_Mono_Price_Int = prices.PriceDoubleSidedBW;
                Double_Color_Price_Int = prices.PriceDoubleSidedColor;

                Single_Mono_Price.text = Single_Mono_Price_Int.ToString();
                Single_Color_Price.text = Single_Color_Price_Int.ToString();
                Double_Mono_Price.text = Double_Mono_Price_Int.ToString();
                Double_Color_Price.text = Double_Color_Price_Int.ToString();

                Scene5ManagerScript.DisableAllPanels();
                Scene5ManagerScript.EnablePrintPricesPanel();
            }
        );
    }








    //====================================
    //Increase / Decrease functions =
    //====================================

    //Double Mono stuff =
    public void ClickedIncrease_DoubleMono_Price()
    {
        if (Double_Mono_Price_Int >= 20)
        {
            Scene5ManagerScript.MessageText.text = "Prices cannot be higher than 20 rupees.";

            Double_Mono_Price_Int = 20;
            Double_Mono_Price.text = Double_Mono_Price_Int.ToString();

            Scene5ManagerScript.EnableMessagePanel();
            return;
        }

        Double_Mono_Price_Int += 0.5;
        Double_Mono_Price.text = Double_Mono_Price_Int.ToString();
    }

    public void ClickedDecrease_DoubleMono_Price()
    {
        if(Double_Mono_Price_Int <= 0.5)
        {
            Scene5ManagerScript.MessageText.text = "Prices cannot be lower than 0.5 rupee.";
            Scene5ManagerScript.EnableMessagePanel();

            Double_Mono_Price_Int = 0.5;
            Double_Mono_Price.text = Double_Mono_Price_Int.ToString();

            return;
        }

        Double_Mono_Price_Int -= 0.5;
        Double_Mono_Price.text = Double_Mono_Price_Int.ToString();
    }


    //Double Colored stuff =
    public void ClickedIncrease_DoubleColor_Price()
    {
        if (Double_Color_Price_Int >= 20)
        {
            Scene5ManagerScript.MessageText.text = "Prices cannot be higher than 20 rupees.";

            Double_Color_Price_Int = 20;
            Double_Color_Price.text = Double_Color_Price_Int.ToString();

            Scene5ManagerScript.EnableMessagePanel();
            return;
        }

        Double_Color_Price_Int += 0.5;
        Double_Color_Price.text = Double_Color_Price_Int.ToString();
    }

    public void ClickedDecrease_DoubleColor_Price()
    {
        if (Double_Color_Price_Int <= 0.5)
        {
            Scene5ManagerScript.MessageText.text = "Prices cannot be lower than 0.5 rupee.";
            Scene5ManagerScript.EnableMessagePanel();

            Double_Color_Price_Int = 0.5;
            Double_Color_Price.text = Double_Color_Price_Int.ToString();

            return;
        }

        Double_Color_Price_Int -= 0.5;
        Double_Color_Price.text = Double_Color_Price_Int.ToString();
    }


    //Single Mono stuff =
    public void ClickedIncrease_SingleMono_Price()
    {
        if (Single_Mono_Price_Int >= 20)
        {
            Scene5ManagerScript.MessageText.text = "Prices cannot be higher than 20 rupees.";

            Single_Mono_Price_Int = 20;
            Single_Mono_Price.text = Single_Mono_Price_Int.ToString();

            Scene5ManagerScript.EnableMessagePanel();
            return;
        }

        Single_Mono_Price_Int += 0.5;
        Single_Mono_Price.text = Single_Mono_Price_Int.ToString();
    }

    public void ClickedDecrease_SingleMono_Price()
    {
        if (Single_Mono_Price_Int <= 0.5)
        {
            Scene5ManagerScript.MessageText.text = "Prices cannot be lower than 0.5 rupee.";
            Scene5ManagerScript.EnableMessagePanel();

            Single_Mono_Price_Int = 0.5;
            Single_Mono_Price.text = Single_Mono_Price_Int.ToString();

            return;
        }

        Single_Mono_Price_Int -= 0.5;
        Single_Mono_Price.text = Single_Mono_Price_Int.ToString();
    }


    //Single Colored stuff =
    public void ClickedIncrease_SingleColor_Price()
    {
        if (Single_Color_Price_Int >= 20)
        {
            Scene5ManagerScript.MessageText.text = "Prices cannot be higher than 20 rupees.";

            Single_Color_Price_Int = 20;
            Single_Color_Price.text = Single_Color_Price_Int.ToString();

            Scene5ManagerScript.EnableMessagePanel();
            return;
        }

        Single_Color_Price_Int += 0.5;
        Single_Color_Price.text = Single_Color_Price_Int.ToString();
    }

    public void ClickedDecrease_SingleColor_Price()
    {
        if (Single_Color_Price_Int <= 0.5)
        {
            Scene5ManagerScript.MessageText.text = "Prices cannot be lower than 0.5 rupee.";
            Scene5ManagerScript.EnableMessagePanel();

            Single_Color_Price_Int = 0.5;
            Single_Color_Price.text = Single_Color_Price_Int.ToString();

            return;
        }

        Single_Color_Price_Int -= 0.5;
        Single_Color_Price.text = Single_Color_Price_Int.ToString();
    }









    //Previous page button functionality =
    public void ClickedPreviousPageButton()
    {
        Debug.Log("Clicked Previous page button.");

        Scene5ManagerScript.DisableAllPanels();
        Scene5ManagerScript.EnableSettingsPanel();
    }

    //Proceed button functionality =
    public void Proceed()
    {
        Debug.Log("Clicked Proceed button.");

        if(!CheckPasswordLength())
        {
            Scene5ManagerScript.EnableMessagePanel();

            return;
        }

        Scene5BackendScript.UpdatePricing
        (
            Script1.StationeryInfoObject.StationeryID,
            PasswordInput.text,
            Single_Mono_Price_Int,
            Single_Color_Price_Int,
            Double_Mono_Price_Int,
            Double_Color_Price_Int,
            (Success) => 
            { 
                if(!Success)
                {
                    Scene5ManagerScript.MessageText.text =  "Error: Make sure you are connected to network, " 
                                                         +  "& have used the correct password.";

                    Scene5ManagerScript.EnableMessagePanel();

                    return;
                }

                Scene5ManagerScript.DisableAllPanels();
                Scene5ManagerScript.EnableSettingsPanel();

                Scene5ManagerScript.MessageText.text = "Pricing successfully updated.";
                Scene5ManagerScript.EnableMessagePanel();
            }
        );
    }

    //CheckPasswordLength() = Checks if Password length is greater than 9 or not.
    public bool CheckPasswordLength()
    {
        if (PasswordInput.text.Length <= 0)
        {
            Scene5ManagerScript.MessageText.text = "Password field cannot be empty.";

            return false;
        }
        else if (PasswordInput.text.Length < 9)
        {
            Scene5ManagerScript.MessageText.text = "Password has to be of atleast 9 characters.";

            return false;
        }
        else
        {
            return true;
        }
    }
}
