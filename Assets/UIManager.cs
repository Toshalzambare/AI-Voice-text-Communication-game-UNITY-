using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("AI Manager")]
    public GeminiManager geminiManager;

    [Header("Character Animator")]
    public Animator characterAnimator;

    [Header("UI Elements")]
    public TMP_InputField promptInputField;
    public TMP_InputField responseText;
    public ScrollRect responseScrollRect;
    public Button sendButton;

    [Header("Typewriter Effect")]
    public float typewriterSpeed = 0.05f;

    private Coroutine typewriterCoroutine;

    // A flag to safely signal when we need to scroll.
    private bool shouldScrollToBottom = false;

    void Start()
    {
        if (sendButton == null || promptInputField == null || geminiManager == null || characterAnimator == null || responseScrollRect == null || responseText == null)
        {
            Debug.LogError("UIManager is missing one or more references! Please check the Inspector.");
            return;
        }
        sendButton.onClick.AddListener(OnSendButtonClicked);
        responseText.readOnly = true;
    }

    // This function runs every frame, but AFTER all other updates.
    // This is the safest place to make UI adjustments.
    void LateUpdate()
    {
        // If the flag has been raised by the typewriter...
        if (shouldScrollToBottom)
        {
            // ...scroll to the bottom and then reset the flag.
            responseScrollRect.verticalNormalizedPosition = 0f;
            shouldScrollToBottom = false;
        }
    }

    private void OnSendButtonClicked()
    {
        string userPrompt = promptInputField.text;
        if (string.IsNullOrEmpty(userPrompt)) return;
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            characterAnimator.SetTrigger("stopTalking");
        }
        promptInputField.text = "";
        responseText.text = "Thinking...";
        sendButton.interactable = false;
        geminiManager.AskGemini(userPrompt, HandleGeminiResponse);
    }

    private void HandleGeminiResponse(string response)
    {
        sendButton.interactable = true;
        typewriterCoroutine = StartCoroutine(ShowTextTypewriter(response));
    }

    private IEnumerator ShowTextTypewriter(string textToType)
    {
        responseText.readOnly = true;
        responseText.text = string.Empty;
        characterAnimator.SetTrigger("startTalking");

        foreach (char c in textToType)
        {
            responseText.text += c;

            // Instead of trying to scroll here, we just "raise the flag".
            // The LateUpdate function will see this flag and handle the scrolling safely.
            shouldScrollToBottom = true;

            yield return new WaitForSeconds(typewriterSpeed);
        }

        characterAnimator.SetTrigger("stopTalking");
        responseText.readOnly = false;
    }
}
