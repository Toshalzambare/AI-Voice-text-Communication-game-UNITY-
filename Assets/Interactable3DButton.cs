using UnityEngine;
using UnityEngine.Events; // Make sure this line is at the top

public class Interactable3DButton : MonoBehaviour
{
    // This name now matches what InputManager is looking for.
    public UnityEvent OnButtonClicked;
}