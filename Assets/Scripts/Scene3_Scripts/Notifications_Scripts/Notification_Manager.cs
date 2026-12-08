//namespaces =
using UnityEngine;
using System.Collections.Generic;






//This class is used to define a notification's details before instantiating a Notification.
public class Notification_Details
{
    public Notification_Manager.NotificationType notificationType;
    public string NotificationMessage;

    public Notification_Details(Notification_Manager.NotificationType notificationType)
    {
        this.notificationType = notificationType;
        this.NotificationMessage = null;
    }

    public Notification_Details(Notification_Manager.NotificationType notificationType, string NotificationMessage)
    {
        this.notificationType = notificationType;
        this.NotificationMessage = NotificationMessage;
    }
}






public class Notification_Manager : MonoBehaviour
{
    //Scene3Manager reference
    [SerializeField] public Scene3Manager Scene3ManagerScript;

    //PopUp transform.
    [SerializeField] Transform Notification_Transform;

    //PopUp Prefab.
    [SerializeField] GameObject Notification_Prefab;

    //Does any other notification currently exist?
    public bool IsNotificationPanel_Active = false;




    //This is an enum which specifies the type of Notification Message, and hence the functionality of it's button.
    public enum NotificationType
    {
        Caution,
        LowPages
    }






    //This is the queue of Notifications.
    Queue<Notification_Details> NotificationQueue = new Queue<Notification_Details>();

    public void Enqueue(Notification_Details notification)
    {
        //Debug.Log("Notification Details object = ");
        //Debug.Log("Notification type = " + notification.notificationType);
        //Debug.Log("Notification message = " + notification.NotificationMessage);

        NotificationQueue.Enqueue(notification);

        Instantiate_Notification();
    }

    public void Dequeue()
    {
        //Dequeue() on an empty Queue throws an exception, so this is checked first.
        if (NotificationQueue.Count <= 0)
        {
            return;
        }

        NotificationQueue.Dequeue();
    }

    public void ClearQueue()
    {
        NotificationQueue.Clear();
    }





    public void Instantiate_Notification()
    {
        //Checking if the queue is empty or not.
        if (NotificationQueue.Count <= 0)
        {
            //Do nothing.
            return;
        }

        //Checking if any other Notification is active or not.
        if (IsNotificationPanel_Active)
        {
            //Do nothing.
            return;
        }

        IsNotificationPanel_Active = true;




        GameObject Notification = Instantiate(Notification_Prefab, Notification_Transform);
        Notification NotificationScript = Notification.GetComponent<Notification>();

        NotificationType Current_NotificationType = NotificationQueue.Peek().notificationType;
        string Current_NotificationMessage = NotificationQueue.Peek().NotificationMessage;

        Debug.Log("Current_NotificationMessage = " + Current_NotificationMessage);




        if (Current_NotificationMessage != null)
        {
            NotificationScript.Set_NotificationDetail(this, Current_NotificationMessage, Current_NotificationType);
        }
        else
        {
            NotificationScript.Set_NotificationDetail(this, Current_NotificationType);
        }




        //This starts the Notification's 15 second timer, after which it destroys itself.
        //The timer runs on the Notification's own object (not on this manager), so it stops automatically if the Notification
        //is destroyed earlier, for example when its button is pressed.
        NotificationScript.Start_AutoDestroy();

        NotificationQueue.Dequeue();
    }
}