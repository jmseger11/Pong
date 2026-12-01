using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenuNavigation : MonoBehaviour
{
    [Tooltip("The top button in this menu/panel that should be highlighted first.")]
    [SerializeField] private Selectable firstSelectedButton;

    private GameObject lastValidSelection;
    private Vector2 lastMousePosition;

    private void OnEnable()
    {
        if (Mouse.current != null)
            lastMousePosition = Mouse.current.position.ReadValue();

        SelectFirstButton();
    }

    private void Start()
    {
        SelectFirstButton();
    }

    public void SelectFirstButton()
    {
        if (firstSelectedButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(firstSelectedButton.gameObject);
            lastValidSelection = firstSelectedButton.gameObject;
        }
    }

    private void Update()
    {
        if (EventSystem.current == null || Keyboard.current == null)
            return;

        GameObject current = EventSystem.current.currentSelectedGameObject;

        // If the selected button was disabled (e.g., AI button in 2P mode), clear it cleanly
        if (current != null)
        {
            Selectable sel = current.GetComponent<Selectable>();
            if (sel != null && !sel.IsInteractable())
            {
                EventSystem.current.SetSelectedGameObject(null);
                current = null;
            }
        }

        // Track the last valid interactable button
        if (current != null && current.activeInHierarchy)
        {
            lastValidSelection = current;
        }

        // If the mouse moves, clear keyboard selection so only mouse hover highlights buttons
        if (Mouse.current != null)
        {
            Vector2 currentMousePos = Mouse.current.position.ReadValue();
            if ((currentMousePos - lastMousePosition).sqrMagnitude > 4f)
            {
                lastMousePosition = currentMousePos;

                if (current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                    return;
                }
            }
        }

        // Restore keyboard highlight if W/S or Up/Down is pressed after using the mouse
        if (current == null &&
            (Keyboard.current.wKey.wasPressedThisFrame ||
             Keyboard.current.sKey.wasPressedThisFrame ||
             Keyboard.current.upArrowKey.wasPressedThisFrame ||
             Keyboard.current.downArrowKey.wasPressedThisFrame))
        {
            if (lastValidSelection != null && lastValidSelection.activeInHierarchy)
            {
                Selectable lastSel = lastValidSelection.GetComponent<Selectable>();
                if (lastSel != null && lastSel.IsInteractable())
                {
                    EventSystem.current.SetSelectedGameObject(lastValidSelection);
                    return;
                }
            }

            SelectFirstButton();
        }
    }
}