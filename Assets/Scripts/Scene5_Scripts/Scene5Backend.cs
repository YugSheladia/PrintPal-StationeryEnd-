//namespaces =
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;






public class Scene5Backend : MonoBehaviour
{
    //Script references =
    [SerializeField] Scene5Manager Scene5ManagerScript;
    
    //Server URL =
    public string ServerURL = "https://printpal-backend.onrender.com";








    //To get all printers connected to the PC using a server request.
    public IEnumerator GetPrinters(System.Action<Scene2Backend.PrinterInfo[]> OnComplete)
    {
        using (UnityWebRequest Request = UnityWebRequest.Get("https://printpal-backend.onrender.com/printers2"))
        {
            yield return Request.SendWebRequest();

            if (Request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError
                (
                    "Failed to get printers: " +
                    Request.error
                );

                OnComplete?.Invoke(null);

                yield break;
            }

            string ResponseText = Request.downloadHandler.text;

            Debug.Log("Raw = " + ResponseText);

            Scene2Backend.PrintersResponse Response =
                JsonUtility.FromJson<Scene2Backend.PrintersResponse>(ResponseText);

            if (Response == null)
            {
                Debug.LogError("Printer response is null.");

                OnComplete?.Invoke(null);

                yield break;
            }

            if (!Response.success)
            {
                Debug.LogError(Response.message);

                OnComplete?.Invoke(null);

                yield break;
            }

            if (Response.printers == null)
            {
                Debug.LogError("Printers array is null.");

                OnComplete?.Invoke(null);

                yield break;
            }

            OnComplete?.Invoke(Response.printers);
        }
    }








    // To get printers saved in database - StationeryPrinters.
    public IEnumerator GetApprovedPrintersFromServer
    (
        int StationeryID,
        System.Action<bool> OnComplete
    )
    {
        UnityWebRequest request = UnityWebRequest.Get
        (
            "https://printpal-backend.onrender.com/stationery/printers/" + StationeryID
        );

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);

            Scene5ManagerScript.MessageText.text = "Failed to retrieve approved printers\nTry again later.";

            OnComplete?.Invoke(false);
            yield break;
        }

        //Debug.Log
        //(
        //    "Raw Printer Response =\n" +
        //    request.downloadHandler.text
        //);

        Scene2Backend.GetApprovedPrintersResponse response =
            JsonUtility.FromJson<Scene2Backend.GetApprovedPrintersResponse>
            (
                request.downloadHandler.text
            );

        if (!response.Success)
        {
            Debug.LogError("Failed to retrieve approved printers.");

            Scene5ManagerScript.MessageText.text = "Failed to retrieve approved printers\nTry again later.";

            OnComplete?.Invoke(false);
            yield break;
        }

        List<Printer> printers = new();

        foreach (Scene2Backend.ApprovedPrinter approvedPrinter in response.Printers)
        {
            Printer printer = new Printer();

            printer.Name = approvedPrinter.PrinterName;
            printer.StationeryPrinterID = approvedPrinter.StationeryPrinterID;

            printer.IsSelected = true;

            //IsOnline = true as this status is not decided by the server, but instead by the printer's actual activity.
            printer.IsOnline = true;

            //IsBusy = false as this status is not decided byt the server, but instead by the printer's actual activity.
            printer.IsBusy = false;

            //This status isn't used yet, and hence it kept false by default.
            printer.AutomaticPrinting = false;

            printer.SupportsDoubleSidedPrinting = approvedPrinter.SupportsDoubleSidedPrinting;
            printer.SupportsColorPrinting = approvedPrinter.SupportsColorPrinting;

            printer.PPM = approvedPrinter.PPM;

            printer.PageCapacity = approvedPrinter.PageCapacity;
            printer.PagesLeft = approvedPrinter.PagesLeft;

            printers.Add(printer);
        }

        Script1.SetPrinters(printers);

        Debug.Log($"Retrieved {printers.Count} approved printers.");

        //Script1.PrintAllPrinterDetails();

        OnComplete?.Invoke(true);
    }








    // To save the printers which were selected in 'Settings -> Update Printer' in database - StationeryPrinters.
    public void SaveApprovedPrinters
    (
        List<Printer> SelectedPrinters,
        System.Action<bool> OnComplete
    )
    {
        StartCoroutine
        (
            Coroutine_SaveApprovedPrinters
            (
                SelectedPrinters,
                OnComplete
            )
        );
    }

    IEnumerator Coroutine_SaveApprovedPrinters
    (
        List<Printer> SelectedPrinters,
        System.Action<bool> OnComplete
    )
    {
        Scene2Backend.SaveStationeryPrintersRequest Request = new Scene2Backend.SaveStationeryPrintersRequest();

        Request.StationeryID = Script1.StationeryInfoObject.StationeryID;

        Request.Printers = SelectedPrinters;

        string Json = JsonUtility.ToJson(Request);

        UnityWebRequest RequestObject = new UnityWebRequest
        (
            ServerURL + "/stationery/printers",
            "POST"
        );

        byte[] Body = Encoding.UTF8.GetBytes(Json);

        RequestObject.uploadHandler = new UploadHandlerRaw(Body);
        RequestObject.downloadHandler = new DownloadHandlerBuffer();

        RequestObject.SetRequestHeader
        (
            "Content-Type",
            "application/json"
        );

        yield return RequestObject.SendWebRequest();

        if (RequestObject.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(RequestObject.error);

            OnComplete?.Invoke(false);

            yield break;
        }

        Scene2Backend.SaveStationeryPrintersResponse Response =
        JsonUtility.FromJson<Scene2Backend.SaveStationeryPrintersResponse>
        (
            RequestObject.downloadHandler.text
        );

        if (!Response.Success)
        {
            Debug.LogError(Response.Message);

            OnComplete?.Invoke(false);

            yield break;
        }

        Debug.Log("Approved printers saved.");

        OnComplete?.Invoke(true);
    }









    //====================================
    //Getting the stationery's prices =
    //====================================

    //These are the four prices of a stationery, in rupees per printed sheet.
    //The field names must match the names the backend sends, so don't rename them.
    [System.Serializable]
    public class PricingValues
    {
        public double PriceSingleSidedColor;
        public double PriceDoubleSidedColor;
        public double PriceSingleSidedBW;
        public double PriceDoubleSidedBW;
    }

    //This is the backend's reply to GET /stationery/pricing/:StationeryID.
    //Message is only filled when something goes wrong (for example "Stationery not found.").
    [System.Serializable]
    public class PricingResponse
    {
        public bool Success;
        public string Message;

        public int StationeryID;
        public string StationeryName;

        public PricingValues Pricing;
    }


    //This function can be called from PrintPrices.cs. It starts the coroutine which gets the prices from the backend.
    //OnComplete (optional) is called with true and the prices if they were received, or with false and null if not.
    public void GetPricing
    (
        int stationeryID,
        System.Action<bool, PricingValues> OnComplete = null
    )
    {
        StartCoroutine
        (
            Coroutine_GetPricing
            (
                stationeryID,
                OnComplete
            )
        );
    }


    //This gets the prices of one stationery from the backend.
    IEnumerator Coroutine_GetPricing
    (
        int stationeryID,
        System.Action<bool, PricingValues> OnComplete
    )
    {
        using (UnityWebRequest request = UnityWebRequest.Get(
            "https://printpal-backend.onrender.com/stationery/pricing/" + stationeryID))
        {
            yield return request.SendWebRequest();

            //Reading the backend's reply. If it wasn't JSON, response stays null.
            PricingResponse response = null;

            try
            {
                response = JsonUtility.FromJson<PricingResponse>(
                    request.downloadHandler.text
                );
            }
            catch
            {
                //The reply wasn't JSON.
            }

            if (request.result == UnityWebRequest.Result.Success && response != null && response.Success && response.Pricing != null)
            {
                Debug.Log("Prices received.");

                OnComplete?.Invoke(true, response.Pricing);
            }
            else
            {
                //Using the backend's message if it sent one.
                string errorMessage = request.error;

                if (response != null && !string.IsNullOrEmpty(response.Message))
                {
                    errorMessage = response.Message;
                }

                Debug.LogError("Getting prices failed: " + errorMessage);

                OnComplete?.Invoke(false, null);
            }
        }
    }










    //====================================
    //Updating the stationery's prices =
    //====================================

    //This is the body sent to the backend's POST /stationery/pricing route.
    //The field names must match the names the backend reads, so don't rename them.
    [System.Serializable]
    public class PricingUpdateRequest
    {
        public int StationeryID;
        public string Password;

        public double PriceSingleSidedColor;
        public double PriceDoubleSidedColor;
        public double PriceSingleSidedBW;
        public double PriceDoubleSidedBW;
    }

    //This is the backend's reply (only used to read the error message when something goes wrong).
    [System.Serializable]
    public class PricingUpdateResponse
    {
        public bool Success;
        public string Message;
    }


    //This function can be called from PrintPrices.cs. It starts the coroutine which saves the prices in the backend.
    //Prices are in rupees per printed sheet. OnComplete (optional) is called with true if the prices were saved,
    //or false if they weren't.
    public void UpdatePricing
    (
        int stationeryID,
        string password,
        double singleMonoPrice,
        double singleColorPrice,
        double doubleMonoPrice,
        double doubleColorPrice,
        System.Action<bool> OnComplete = null
    )
    {
        StartCoroutine
        (
            Coroutine_UpdatePricing
            (
                stationeryID,
                password,
                singleMonoPrice,
                singleColorPrice,
                doubleMonoPrice,
                doubleColorPrice,
                OnComplete
            )
        );
    }


    //This sends the prices of one stationery to the backend.
    //The backend only accepts the change if the password belongs to that stationery.
    IEnumerator Coroutine_UpdatePricing
    (
        int stationeryID,
        string password,
        double singleMonoPrice,
        double singleColorPrice,
        double doubleMonoPrice,
        double doubleColorPrice,
        System.Action<bool> OnComplete
    )
    {
        string json = JsonUtility.ToJson(new PricingUpdateRequest
        {
            StationeryID = stationeryID,
            Password = password,

            PriceSingleSidedBW = singleMonoPrice,
            PriceSingleSidedColor = singleColorPrice,
            PriceDoubleSidedBW = doubleMonoPrice,
            PriceDoubleSidedColor = doubleColorPrice
        });

        using (UnityWebRequest request = new UnityWebRequest(
            "https://printpal-backend.onrender.com/stationery/pricing",
            "POST"))
        {
            byte[] body = System.Text.Encoding.UTF8.GetBytes(json);

            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("Prices updated.");

                OnComplete?.Invoke(true);
            }
            else
            {
                //Using the backend's message (for example "Incorrect password.") if it sent one.
                string errorMessage = request.error;

                try
                {
                    PricingUpdateResponse response = JsonUtility.FromJson<PricingUpdateResponse>(
                        request.downloadHandler.text
                    );

                    if (response != null && !string.IsNullOrEmpty(response.Message))
                    {
                        errorMessage = response.Message;
                    }
                }
                catch
                {
                    //The reply wasn't JSON, so the request's own error stays.
                }

                Debug.LogWarning("Updating prices failed: " + errorMessage);

                OnComplete?.Invoke(false);
            }
        }
    }
}
