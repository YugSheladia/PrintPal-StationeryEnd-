using UnityEngine;
using static Scene2Backend;

public class RevenuePageManager : MonoBehaviour
{
    [SerializeField] private Scene2Manager Scene2ManagerScript;
    [SerializeField] private Scene2Backend Scene2BackendScript;

    [SerializeField] private GameObject RevenuePanelPrefab;
    [SerializeField] private GameObject RevenuePanelsParent;




    public void CreateRevenuePanel(RevenueDetails Revenue)
    {
        GameObject RevenuePanelObject = Instantiate
        (
            RevenuePanelPrefab,
            RevenuePanelsParent.transform
        );

        RevenuePanel RevenuePanelScript = RevenuePanelObject.GetComponent<RevenuePanel>();

        RevenuePanelScript.SetRevenuePanelInfo
        (
            Revenue.RevenueDate, 
            Revenue.Revenue, 
            Revenue.TotalOrders,
            Revenue.CompletedOrders,
            Revenue.TotalPagesPrinted
        );
    }





    public void DestroyAllRevenuePanels()
    {
        foreach (Transform Child in RevenuePanelsParent.transform)
        {
            Destroy(Child.gameObject);
        }
    }
}