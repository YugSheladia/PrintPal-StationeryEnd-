//namespaces =
using UnityEngine;



public class OrderStatusInfo : MonoBehaviour
{
    //Script references =
    Scene2Manager Scene2ManagerScript;



    //Object references =
    GameObject OrdersStatusPanel;




    //Providing neccessary references =
    public void SetScene2ManagerScript(Scene2Manager Scene2ManagerScript)
    {
        this.Scene2ManagerScript = Scene2ManagerScript; 
    }

    public void SetOrdersStatusPanel(GameObject OrdersStatusPanel)
    {
        this.OrdersStatusPanel = OrdersStatusPanel;
    }




    //To go from OrderStatusInfo page -> OrderStatusManager page.
    public void ClickedPreviousPageButton()
    {
        Destroy(gameObject);

        Scene2ManagerScript.DisableAllPanels();
        Scene2ManagerScript.EnableOrdersPage();

        if (OrdersStatusPanel != null)
        {
            OrdersStatusPanel.SetActive(true);
        }
    }
}
