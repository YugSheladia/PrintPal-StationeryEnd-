using UnityEngine;

//Writes one line to the log when the game starts, saying whether PRINTPAL_PDFSHARP is set for THIS build / Editor.
//It can be deleted once the check is done.
public static class DefineCheck
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Report()
    {
#if PRINTPAL_PDFSHARP
        Debug.Log("[DefineCheck] PRINTPAL_PDFSHARP is SET - the header merge is available.");
#else
        Debug.LogWarning("[DefineCheck] PRINTPAL_PDFSHARP is NOT set - the header will print as a separate job.");
#endif
    }
}