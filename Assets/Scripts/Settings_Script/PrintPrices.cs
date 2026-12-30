//namespaces =
using UnityEngine;
using TMPro;
using static Settings_Backend;





public class PrintPrices : MonoBehaviour
{
    //Reference to relevant scripts =
    [SerializeField] ControlPanel ControlPanelScript;
    [SerializeField] Settings_Backend Settings_BackendScript;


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


    //Making a request object which will be sent to Settings_Backend.
    PricingUpdateRequest Request;






    public void Retrieve_Prices()
    {
        Settings_BackendScript.GetPricing
        (
            Script1.StationeryInfoObject.StationeryID, 
            (received, prices) =>
            {
                if (!received)
                {
                    ControlPanelScript.DisableAllPanels();
                    ControlPanelScript.EnableSettingsPanel();

                    ControlPanelScript.MessageText.text = "Couldn't retrieve print prices from the server. "
                                                         + "Try again later.";

                    ControlPanelScript.EnableMessagePanel();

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

                ControlPanelScript.DisableAllPanels();
                ControlPanelScript.EnablePrintPricesPanel();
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
            ControlPanelScript.MessageText.text = "Prices cannot be higher than 20 rupees.";

            Double_Mono_Price_Int = 20;
            Double_Mono_Price.text = Double_Mono_Price_Int.ToString();

            ControlPanelScript.EnableMessagePanel();
            return;
        }

        Double_Mono_Price_Int += 0.5;
        Double_Mono_Price.text = Double_Mono_Price_Int.ToString();
    }

    public void ClickedDecrease_DoubleMono_Price()
    {
        if(Double_Mono_Price_Int <= 0.5)
        {
            ControlPanelScript.MessageText.text = "Prices cannot be lower than 0.5 rupee.";
            ControlPanelScript.EnableMessagePanel();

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
            ControlPanelScript.MessageText.text = "Prices cannot be higher than 20 rupees.";

            Double_Color_Price_Int = 20;
            Double_Color_Price.text = Double_Color_Price_Int.ToString();

            ControlPanelScript.EnableMessagePanel();
            return;
        }

        Double_Color_Price_Int += 0.5;
        Double_Color_Price.text = Double_Color_Price_Int.ToString();
    }

    public void ClickedDecrease_DoubleColor_Price()
    {
        if (Double_Color_Price_Int <= 0.5)
        {
            ControlPanelScript.MessageText.text = "Prices cannot be lower than 0.5 rupee.";
            ControlPanelScript.EnableMessagePanel();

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
            ControlPanelScript.MessageText.text = "Prices cannot be higher than 20 rupees.";

            Single_Mono_Price_Int = 20;
            Single_Mono_Price.text = Single_Mono_Price_Int.ToString();

            ControlPanelScript.EnableMessagePanel();
            return;
        }

        Single_Mono_Price_Int += 0.5;
        Single_Mono_Price.text = Single_Mono_Price_Int.ToString();
    }

    public void ClickedDecrease_SingleMono_Price()
    {
        if (Single_Mono_Price_Int <= 0.5)
        {
            ControlPanelScript.MessageText.text = "Prices cannot be lower than 0.5 rupee.";
            ControlPanelScript.EnableMessagePanel();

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
            ControlPanelScript.MessageText.text = "Prices cannot be higher than 20 rupees.";

            Single_Color_Price_Int = 20;
            Single_Color_Price.text = Single_Color_Price_Int.ToString();

            ControlPanelScript.EnableMessagePanel();
            return;
        }

        Single_Color_Price_Int += 0.5;
        Single_Color_Price.text = Single_Color_Price_Int.ToString();
    }

    public void ClickedDecrease_SingleColor_Price()
    {
        if (Single_Color_Price_Int <= 0.5)
        {
            ControlPanelScript.MessageText.text = "Prices cannot be lower than 0.5 rupee.";
            ControlPanelScript.EnableMessagePanel();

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

        ControlPanelScript.DisableAllPanels();
        ControlPanelScript.EnableSettingsPanel();
    }

    //Proceed button functionality =
    public void Proceed()
    {
        Debug.Log("Clicked Proceed button.");

        if(!CheckPasswordLength())
        {
            ControlPanelScript.EnableMessagePanel();

            return;
        }

        Settings_BackendScript.UpdatePricing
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
                    ControlPanelScript.MessageText.text =  "Error: Make sure you are connected to network, " 
                                                         +  "& have used the correct password.";

                    ControlPanelScript.EnableMessagePanel();

                    return;
                }

                ControlPanelScript.DisableAllPanels();
                ControlPanelScript.EnableSettingsPanel();

                ControlPanelScript.MessageText.text = "Pricing successfully updated.";
                ControlPanelScript.EnableMessagePanel();
            }
        );
    }

    //CheckPasswordLength() = Checks if Password length is greater than 9 or not.
    public bool CheckPasswordLength()
    {
        if (PasswordInput.text.Length <= 0)
        {
            ControlPanelScript.MessageText.text = "Password field cannot be empty.";

            return false;
        }
        else if (PasswordInput.text.Length < 9)
        {
            ControlPanelScript.MessageText.text = "Password has to be of atleast 9 characters.";

            return false;
        }
        else
        {
            return true;
        }
    }
}
