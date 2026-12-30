//namespaces =
using UnityEngine;
using TMPro;
using System.Collections;





public class Scene2Manager : MonoBehaviour
{
    //Script references =    
    [SerializeField] Scene2Backend Scene2BackendScript;

    [SerializeField] public HomePage     HomePageScript;
    [SerializeField] public ControlPanel ControlPanelScript;

    [SerializeField] Notification_Manager Notification_ManagerScript;



    //All panels in Scene3
    [SerializeField] GameObject OrdersPage;
    



    [SerializeField] GameObject InvisiblePanel;




    //Notification panel
    [SerializeField] GameObject MessagePanel;
    [SerializeField] public TMP_Text MessageText;





    private void Start()
    {
        DisableAllPanels();

        HomePageScript.StartHomePage();
    }









    //Enabling & disabling panels =
    public void DisableAllPanels()
    {
        //Debug.Log("Scene3Manager.DisabledAllPanels()");

        DisableInvisiblePanel();
        DisableMessagePanel();

        DisableOrdersPage();
    }







    public void EnableInvisiblePanel()
    {
        InvisiblePanel.SetActive(true);
    }
    public void DisableInvisiblePanel()
    {
        InvisiblePanel.SetActive(false);
    }








    public void EnableOrdersPage()
    {
        OrdersPage.SetActive(true);
    }
    public void DisableOrdersPage()
    {
        OrdersPage.SetActive(false);
    }











    //Message Panel functions =
    private Coroutine MessagePanelCoroutine;
    public void EnableMessagePanel()
    {
        if (MessagePanelCoroutine != null)
        {
            StopCoroutine(MessagePanelCoroutine);
        }

        MessagePanel.SetActive(true);

        MessagePanelCoroutine = StartCoroutine(CoroutineMessagePanelHandler());
    }
    public void DisableMessagePanel()
    {
        if (MessagePanelCoroutine != null)
        {
            StopCoroutine(MessagePanelCoroutine);
            MessagePanelCoroutine = null;
        }

        MessagePanel.SetActive(false);
    }
    IEnumerator CoroutineMessagePanelHandler()
    {
        yield return new WaitForSeconds(5);

        MessagePanel.SetActive(false);
        MessagePanelCoroutine = null;
    }














    //This is a function which can be called from anywhere on Scene3, and is used to start the process of Notification generation.
    public void GenerateNotification(Notification_Manager.NotificationType notificationType)
    {
        Notification_Details notification_Details = new Notification_Details(notificationType);
        
        Notification_ManagerScript.Enqueue(notification_Details);
    }

    //This is a function which can be called from anywhere on Scene3, and is used to start the process of Notification generation.
    public void GenerateNotification(Notification_Manager.NotificationType notificationType, string NotificationMessage)
    {
        //Debug.Log("Custom Notification Message" + NotificationMessage);

        Notification_Details notification_Details = new Notification_Details(notificationType, NotificationMessage);

        Notification_ManagerScript.Enqueue(notification_Details);
    }
}
