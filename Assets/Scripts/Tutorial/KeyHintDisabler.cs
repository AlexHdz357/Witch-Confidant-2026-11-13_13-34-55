
using UnityEngine;
using UnityEngine.InputSystem;

public class KeyHintDisabler : MonoBehaviour
{
    public Key keyToPress;

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[keyToPress].wasPressedThisFrame)
        {
            gameObject.SetActive(false);
        }
    }
}
