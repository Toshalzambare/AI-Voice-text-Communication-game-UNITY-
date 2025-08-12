using UnityEngine;
using UnityEngine.UI; // We need this to control the Image component
using TMPro;
using System.Collections; // We need this for the flickering Coroutine

// This script manually adjusts the height of the RectTransform it is attached to.
[RequireComponent(typeof(TMP_InputField))]
[RequireComponent(typeof(RectTransform))]
public class ManualResizer : MonoBehaviour
{
    private TMP_InputField inputField;
    private RectTransform rectTransform;
    private Image backgroundImage; // A reference to the Image for flickering

    void Awake()
    {
        // Get the components that are on this same GameObject.
        inputField = GetComponent<TMP_InputField>();
        rectTransform = GetComponent<RectTransform>();
        backgroundImage = GetComponent<Image>(); // Get the Image component

        // --- Force correct anchor settings for manual resizing ---
        // This ensures that changing the height via sizeDelta works predictably,
        // overriding any conflicting settings in the Inspector.
        // We will anchor the text box to the top of its parent container.
        rectTransform.anchorMin = new Vector2(0.5f, 1);
        rectTransform.anchorMax = new Vector2(0.5f, 1);
        rectTransform.pivot = new Vector2(0.5f, 1);
    }

    // Start the flicker coroutine when the object becomes active.
    void OnEnable()
    {
        StartCoroutine(FlickerImage());
    }

    // This public method will be called by our UIManager to update the height.
    public void AdjustHeight()
    {
        // Set the width of the internal text component to match our own width.
        // This is crucial for correctly calculating the height of wrapped text.
        // We subtract some padding to prevent text from touching the edges.
        float padding = 20f;
        inputField.textComponent.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rectTransform.rect.width - padding);

        // Calculate the height the text needs based on its content.
        float preferredHeight = inputField.textComponent.preferredHeight + padding;

        // Get our own current size.
        Vector2 size = rectTransform.sizeDelta;

        // Update only our own height.
        size.y = preferredHeight;

        // Apply the new size to ourselves.
        rectTransform.sizeDelta = size;
    }

    // This is the image flickering logic you requested.
    private IEnumerator FlickerImage()
    {
        // This is an infinite loop that will run as long as the object is active.
        while (true)
        {
            // Wait for 3 seconds with the image on.
            yield return new WaitForSeconds(3f);

            // Turn the image off if it exists.
            if (backgroundImage != null)
            {
                backgroundImage.enabled = false;
            }

            // Wait for a very short moment.
            yield return new WaitForSeconds(0.1f);

            // Turn the image back on if it exists.
            if (backgroundImage != null)
            {
                backgroundImage.enabled = true;
            }
        }
    }
}
