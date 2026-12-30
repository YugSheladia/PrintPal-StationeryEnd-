//namespaces =
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using static Notification_Manager;





public class Notification : MonoBehaviour
{
    //This is a reference to Notification_Manager script.
    Notification_Manager Notification_Manager_Script;

    //This is a reference to the text written on the Notification.
    [SerializeField] TMP_Text NotificationMessage;

    //This is a reference to the Notification's button's text.
    [SerializeField] TMP_Text Notification_ButtonText;

    //This is an enum used to decide the type of Notification.
    public NotificationType NotificationTypeEnum;

    //Set to true once this Notification has started to destroy itself, so that Destroy() can never run twice.
    private bool IsBeingDestroyed = false;






    //This function is called by Notification_Manager script in order to set the Notification Message's details.
    //It helps create a Notification of a specific type, but with a unique Message.
    public void Set_NotificationDetail
   (
       Notification_Manager Notification_Manager_Script,
       string NotificationMessage,
       NotificationType NotificationTypeEnum
   )
    {
        this.Notification_Manager_Script = Notification_Manager_Script;

        this.NotificationMessage.text = NotificationMessage;
        this.NotificationTypeEnum = NotificationTypeEnum;

        Label_NotificationButton();
    }


    //This function is called by Notification_Manager script in order to set the Notification Message's details.
    //It helps create a Notification of a specific type, with the specific type's predefined Message.
    public void Set_NotificationDetail
    (
        Notification_Manager Notification_Manager_Script,
        NotificationType NotificationTypeEnum
    )
    {
        this.Notification_Manager_Script = Notification_Manager_Script;

        this.NotificationTypeEnum = NotificationTypeEnum;

        //Based on the type of NotificationTypeEnum, the default message for the Notification is decided.
        Set_NotificationMessage();

        Label_NotificationButton();
    }


    //This sets the message text on the Notification based on the Notification type.
    //Called by Set_NotificationDetail().
    private void Set_NotificationMessage()
    {
        if (NotificationTypeEnum == NotificationType.LowPages)
        {
            NotificationMessage.text = "Pages running low.";
        }
        else if (NotificationTypeEnum == NotificationType.Caution)
        {
            NotificationMessage.text = "Pages are about to be over!";
        }
        else
        {
            NotificationMessage.text = "Unspecified!";

            Debug.Log("The type of of Notification Message is unspecified.");
        }
    }


    //Labeling the Notification's button.
    private void Label_NotificationButton()
    {
        if (NotificationTypeEnum == NotificationType.Caution || NotificationTypeEnum == NotificationType.LowPages)
        {
            Notification_ButtonText.text = "->";
        }  
        else
        {
            Notification_ButtonText.text = "Unspecified!";

            Debug.Log("The type of of Notification Message is unspecified.");
        }
    }






    //This function is called when a button of any type of Notification is pressed.
    //It looks at the NotificationTypeEnum and decides on the basis of that, what the Notification button should do.
    public void Clicked_Notification_Button()
    {
        if (NotificationTypeEnum == NotificationType.Caution || NotificationTypeEnum == NotificationType.LowPages)
        {
            Refill_Button();
        }
        else
        {
            Debug.Log("The type of of Notification Message is unspecified.");
        }
    }







    //Refill button.
    private void Refill_Button()
    {
        Debug.Log("Refill Button");

        //Destroying the notification in case Refill button is pressed.
        Destroy();

        Notification_Manager_Script.Scene2ManagerScript.ControlPanelScript.ClickedQueueButton();
    }







    //This function is called by Notification_Manager immediately after instantiation of Notification.
    //It starts the 15 second timer on this Notification's own object.
    public void Start_AutoDestroy()
    {
        StartCoroutine(Destroy_Notification());
    }

    //This waits for 15 seconds, then proceeds to call Destroy().
    //It is a coroutine, so it only runs when started with StartCoroutine() (see Start_AutoDestroy()).
    private IEnumerator Destroy_Notification()
    {
        yield return new WaitForSeconds(15);

        Destroy();
    }

    //This function destroys the Notification's object.
    private void Destroy()
    {
        //Making sure this only ever runs once for a Notification.
        if (IsBeingDestroyed)
        {
            return;
        }

        IsBeingDestroyed = true;

        Destroy(this.gameObject);

        Notification_Manager_Script.IsNotificationPanel_Active = false;

        //Instantiate the next notification.
        Notification_Manager_Script.Instantiate_Notification();
    }
}