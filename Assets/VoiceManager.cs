using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.IO;
using System.Collections;
using TMPro;
using UnityEngine.EventSystems;

public class VoiceManager : MonoBehaviour
{
    [Header("Required Components")]
    public GeminiManager geminiManager;
    public Animator characterAnimator;
    public AudioSource characterAudioSource;

    [Header("UI Elements")]
    public GameObject textModeUIGroup;
    public GameObject voiceModeUIGroup;
    public TMP_Text statusText;
    public TMP_Text captionText; // <-- ADDED FOR CAPTIONS

    // --- NEW: Local Server Endpoints ---
    private readonly string sttEndpoint = "http://127.0.0.1:5000/stt";
    private readonly string ttsEndpoint = "http://127.0.0.1:5000/tts";

    private readonly string tempAudioFileName = "user_recording.wav";
    private bool isRecording = false;
    private AudioClip recording;

    void Start()
    {
        SwitchToTextMode();
    }

    public void SwitchToTextMode()
    {
        textModeUIGroup.SetActive(true);
        voiceModeUIGroup.SetActive(false);
    }

    public void SwitchToVoiceMode()
    {
        textModeUIGroup.SetActive(false);
        voiceModeUIGroup.SetActive(true);
        if (statusText != null) statusText.text = "Hold Record Button to Speak";
    }

    public void OnPointerDown()
    {
        statusText.text = "Listening...";
        recording = Microphone.Start(null, false, 15, 16000); // Changed to 16000Hz for Vosk
        isRecording = true;
    }

    public void OnPointerUp()
    {
        if (!isRecording) return;

        Microphone.End(null);
        isRecording = false;
        statusText.text = "Thinking...";

        byte[] audioData = SaveWav.Save(tempAudioFileName, recording);
        StartCoroutine(ProcessVoiceRequest(audioData));
    }

    private IEnumerator ProcessVoiceRequest(byte[] audioData)
    {
        yield return StartCoroutine(SendToLocalSTT(audioData, (transcribedText) =>
        {
            if (!string.IsNullOrEmpty(transcribedText))
            {
                statusText.text = "AI is generating response...";
                // Add a prefix to the user's question to ask for a summarized, spoken response.
                string voicePrompt = "Please answer the following question concisely, as if you were speaking directly to me. Keep it to one or two sentences: " + transcribedText;

                // Send the new, modified prompt to Gemini.
                geminiManager.AskGemini(voicePrompt, HandleGeminiResponse);
            }
            else
            {
                statusText.text = "Sorry, I couldn't understand. Try again.";
            }
        }));
    }

    private void HandleGeminiResponse(string geminiResponseText)
    {
        statusText.text = "AI is speaking...";
        if (captionText != null) captionText.text = geminiResponseText; // <-- ADDED FOR CAPTIONS

        // The response is already summarized, so display it in the text box
        if (geminiManager.GetComponent<UIManager>() != null)
        {
            geminiManager.GetComponent<UIManager>().responseText.text = geminiResponseText;
        }

        // And send it directly to be converted to speech
        StartCoroutine(SendToLocalTTS(geminiResponseText));
    }

    private IEnumerator SendToLocalSTT(byte[] audioData, System.Action<string> callback)
    {
        using (UnityWebRequest www = UnityWebRequest.PostWwwForm(sttEndpoint, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(audioData);
            www.uploadHandler.contentType = "audio/wav";
            www.downloadHandler = new DownloadHandlerBuffer();

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Local STT Error: " + www.error);
                callback?.Invoke(null);
            }
            else
            {
                var responseJson = JsonUtility.FromJson<WhisperResponse>(www.downloadHandler.text);
                callback?.Invoke(responseJson.text);
            }
        }
    }

    private IEnumerator SendToLocalTTS(string textToSpeak)
    {
        TTSRequest ttsRequest = new TTSRequest { text = textToSpeak };
        string jsonRequestBody = JsonUtility.ToJson(ttsRequest);
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonRequestBody);

        using (UnityWebRequest www = new UnityWebRequest(ttsEndpoint, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Local TTS Error: " + www.error);
                statusText.text = "Error generating speech. Try again.";
            }
            else
            {
                byte[] audioData = www.downloadHandler.data;
                yield return StartCoroutine(PlayReceivedAudio(audioData));
            }
        }
    }

    private IEnumerator PlayReceivedAudio(byte[] audioData)
    {
        string tempPath = Path.Combine(Application.persistentDataPath, "temp_ai_voice.wav"); // Changed to WAV
        File.WriteAllBytes(tempPath, audioData);

        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file://" + tempPath, AudioType.WAV)) // Changed to WAV
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                characterAudioSource.clip = DownloadHandlerAudioClip.GetContent(www);
                characterAudioSource.Play();
                if (characterAnimator != null) characterAnimator.SetTrigger("startTalking");

                yield return new WaitWhile(() => characterAudioSource.isPlaying);

                if (characterAnimator != null) characterAnimator.SetTrigger("stopTalking");
                statusText.text = "Hold Record Button to Speak";
                if (captionText != null) captionText.text = ""; // <-- ADDED FOR CAPTIONS
            }
            else
            {
                Debug.LogError("Audio Playback Error: " + www.error);
                statusText.text = "Error playing audio. Try again.";
            }
        }
    }

    // These class names are fine, we'll just use the fields we need
    [System.Serializable] private class WhisperResponse { public string text; }
    [System.Serializable] private class TTSRequest { public string text; }
}