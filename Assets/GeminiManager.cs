using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// This is the main class that will manage our connection to the Gemini API.
public class GeminiManager : MonoBehaviour
{
    // We make this public so we can drag our API key into it in the Unity Editor.
    // This is more secure than hard-coding the key directly in the script.
    [Header("API Settings")]
    [Tooltip("Your Google AI Studio API Key")]
    public string apiKey;

    // The specific endpoint for the Gemini model we are using.
    private string model = "gemini-1.5-flash";

    // This will hold the response we get from the AI.
    private string aiResponse;

    // --- Data Structures for API Request/Response ---
    // These C# classes are structured to perfectly match the JSON format
    // that the Gemini API expects to receive and sends back.
    // This allows Unity to automatically convert them to and from JSON.

    [Serializable]
    private class GeminiRequest
    {
        public Content[] contents;
    }

    [Serializable]
    private class Content
    {
        public Part[] parts;
    }

    [Serializable]
    private class Part
    {
        public string text;
    }

    [Serializable]
    private class GeminiResponse
    {
        public Candidate[] candidates;
    }

    [Serializable]
    private class Candidate
    {
        public Content content;
    }

    // --- Public Method to Start the AI Query ---

    /// <summary>
    /// Asks a question to the Gemini API.
    /// </summary>
    /// <param name="prompt">The question you want to ask the AI.</param>
    /// <param name="callback">The method to call when the response is received. The AI's answer will be passed as a string.</param>
    public void AskGemini(string prompt, Action<string> callback)
    {
        // Start the web request process as a Coroutine.
        // This is necessary in Unity for operations that don't complete instantly,
        // like waiting for a response from a web server.
        StartCoroutine(SendRequest(prompt, callback));
    }

    // --- Coroutine for Handling the Web Request ---

    private IEnumerator SendRequest(string prompt, Action<string> callback)
    {
        // The full URL for the API request.
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        // --- 1. Create the Request Payload ---
        // We create an instance of our GeminiRequest class and populate it with the user's prompt.
        GeminiRequest requestData = new GeminiRequest
        {
            contents = new Content[]
            {
                new Content
                {
                    parts = new Part[]
                    {
                        new Part { text = prompt }
                    }
                }
            }
        };

        // Convert the C# object to a JSON string.
        string jsonRequestBody = JsonUtility.ToJson(requestData);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonRequestBody);

        // --- 2. Create and Configure the UnityWebRequest ---
        using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            // --- 3. Send the Request and Wait for a Response ---
            Debug.Log("Sending request to Gemini...");
            yield return www.SendWebRequest();

            // --- 4. Handle the Response ---
            if (www.result != UnityWebRequest.Result.Success)
            {
                // If there was an error, log it and send an error message back.
                Debug.LogError("Error: " + www.error);
                Debug.LogError("Error Details: " + www.downloadHandler.text);
                callback?.Invoke("Sorry, there was an error connecting to the AI.");
            }
            else
            {
                // If the request was successful, parse the JSON response.
                Debug.Log("Response received!");
                string jsonResponse = www.downloadHandler.text;
                GeminiResponse responseData = JsonUtility.FromJson<GeminiResponse>(jsonResponse);

                // Extract the actual text content from the complex response structure.
                if (responseData != null && responseData.candidates.Length > 0)
                {
                    aiResponse = responseData.candidates[0].content.parts[0].text;
                }
                else
                {
                    aiResponse = "Sorry, I couldn't generate a response.";
                    Debug.LogWarning("No valid candidates found in the response.");
                }

                // Send the final text back via the callback.
                callback?.Invoke(aiResponse);
            }
        }
    }
}
