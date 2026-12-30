//namespaces =
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;


//To verify if the updated stationery info ( updated through profile info -> view profile -> edit ) has reachwed the server or not.
public class UpdatedStationeryInfoWrapper
{
    public string Message;
    public bool Success;
}




public class ProfileMenu_Backend : MonoBehaviour
{
    //Script references =
    [SerializeField] ControlPanel ControlPanelScript;
    [SerializeField] ViewProfile ViewProfileScript;
 




    //Instantiation of StationeryInfoWrapper Object =
    StationeryInfoWrapper StationeryInfoWrapperObject = new StationeryInfoWrapper();





    //To update a stationery's profile info.
    public void StartCoroutine_UpdateStationeryInfoInServer ( UpdatedStationeryInfo UpdatedStationeryInfoObject )
    {
        StartCoroutine
        (
            UpdateStationeryInfoInServer
            (
                UpdatedStationeryInfoObject,
                null
            )
        );
    }
    public IEnumerator UpdateStationeryInfoInServer ( UpdatedStationeryInfo UpdatedStationeryInfoObject, System.Action<bool> OnComplete )
    {
        string UpdatedStationeryInfoJSON = JsonUtility.ToJson(UpdatedStationeryInfoObject);

        byte[] UpdatedStationeryInfoRaw = System.Text.Encoding.UTF8.GetBytes(UpdatedStationeryInfoJSON);

        UnityWebRequest request = new UnityWebRequest(
                                                        "https://printpal-backend.onrender.com/update-stationeryUser",
                                                        "POST"
                                                     );

        request.uploadHandler = new UploadHandlerRaw(UpdatedStationeryInfoRaw);

        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader(
                                    "Content-Type",
                                    "application/json"
                                );

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            string ServerResponseJSON = request.downloadHandler.text;

            Debug.Log
            (
                "Raw Server Response : \n"
                + ServerResponseJSON
            );

            UpdatedStationeryInfoWrapper Response =
                JsonUtility.FromJson<UpdatedStationeryInfoWrapper>
                (
                    ServerResponseJSON
                );

            if (Response == null)
            {
                Debug.LogError("JSON Parsing Failed.");

                OnComplete?.Invoke(false);

                yield break;
            }

            if (!Response.Success)
            {
                Debug.LogError
                (
                    "Server Error: "
                    + Response.Message
                );

                OnComplete?.Invoke(false);

                yield break;
            }

            Script1.SetStationeryInfo2(UpdatedStationeryInfoObject);

            OnComplete?.Invoke(true);
        }
        else
        {
            Debug.LogError(request.error);

            OnComplete?.Invoke(false);

            ControlPanelScript.DisableInvisiblePanel();

            ControlPanelScript.MessageText.text = "Something went wrong, try again later.";
            ControlPanelScript.EnableMessagePanel();

            yield break;
        }
    }





    //To recieve a stationery's info.
    public IEnumerator GetStationeryInfoFromServer ( System.Action<bool> OnComplete )
    {
        UnityWebRequest request = UnityWebRequest.Get("https://printpal-backend.onrender.com/stationeryInfo/" + Script1.StationeryInfoObject.PhoneNumber); 

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            string ServerResponseJSON = request.downloadHandler.text;
            Debug.Log("Raw Server response = \n" + ServerResponseJSON);

            StationeryInfoWrapperObject =
            JsonUtility.FromJson<StationeryInfoWrapper>
            (
                ServerResponseJSON
            );

            if (StationeryInfoWrapperObject == null)
            {
                Debug.LogError("JSON Parsing Failed.");

                OnComplete?.Invoke(false);

                yield break;
            }

            if (!StationeryInfoWrapperObject.Success)
            {
                Debug.LogError
                (
                    "Server Error: "
                    + StationeryInfoWrapperObject.Message
                );

                OnComplete?.Invoke(false);

                yield break;
            }

            Debug.Log("Stationery info received.");

            Script1.SetStationeryInfo
            (
                StationeryInfoWrapperObject.StationeryInfoObject
            );

            OnComplete?.Invoke(true);
        }
        else
        {
            Debug.LogError("User not found");

            OnComplete?.Invoke(false);

            yield break;
        }
    }
}
