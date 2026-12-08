//namespaces =
using UnityEngine;
using TMPro;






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





    //====================================
    //Increase / Decrease functions =
    //====================================

    //Double Mono stuff =
    public void ClickedIncrease_DoubleMono_Price()
    {
        Double_Mono_Price_Int += 0.5;
        Double_Mono_Price.text = Double_Mono_Price_Int.ToString();
    }

    public void ClickedDecrease_DoubleMono_Price()
    {
        Double_Mono_Price_Int -= 0.5;
        Double_Mono_Price.text = Double_Mono_Price_Int.ToString();
    }


    //Double Colored stuff =
    public void ClickedIncrease_DoubleColor_Price()
    {
        Double_Color_Price_Int += 0.5;
        Double_Color_Price.text = Double_Color_Price_Int.ToString();
    }

    public void ClickedDecrease_DoubleColor_Price()
    {
        Double_Color_Price_Int -= 0.5;
        Double_Color_Price.text = Double_Color_Price_Int.ToString();
    }


    //Single Mono stuff =
    public void ClickedIncrease_SingleMono_Price()
    {
        Single_Mono_Price_Int += 0.5;
        Single_Mono_Price.text = Single_Mono_Price_Int.ToString();
    }

    public void ClickedDecrease_SingleMono_Price()
    {
        Single_Mono_Price_Int -= 0.5;
        Single_Mono_Price.text = Single_Mono_Price_Int.ToString();
    }


    //Single Colored stuff =
    public void ClickedIncrease_SingleColor_Price()
    {
        Single_Color_Price_Int += 0.5;
        Single_Color_Price.text = Single_Color_Price_Int.ToString();
    }

    public void ClickedDecrease_SingleColor_Price()
    {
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
    }
}
