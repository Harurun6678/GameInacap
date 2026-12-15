using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class KenneyButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    private Image frame;
    private Selectable selectable;
    private Color normal;
    private bool hovered, selected;
    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }
    public void Initialize(Image image, Color color)
    {
        frame = image;
        normal = color;
    }
    private bool CanInteract => selectable != null && selectable.IsInteractable();
    public void OnPointerEnter(PointerEventData data)
    {
        hovered = true;
        if (CanInteract)
            KenneyUISound.Play("Hover");
    }
    public void OnPointerExit(PointerEventData data)
    {
        hovered = false;
    }
    public void OnSelect(BaseEventData data)
    {
        selected = true;
    }
    public void OnDeselect(BaseEventData data)
    {
        selected = false;
    }
    private void Update()
    {
        if (frame == null)
            return;
        Color target = !CanInteract ? normal * .35f : hovered || selected ? KenneyTheme.Gold : normal;
        Color now = frame.color;
        if (now == target)
            return; // ya llegó: no se toca el lienzo
        Color next = Color.Lerp(now, target, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
        // Al quedar casi igual se fija el color final, para no redibujar el botón decenas de frames más.
        if (Mathf.Abs(next.r - target.r) + Mathf.Abs(next.g - target.g) + Mathf.Abs(next.b - target.b) + Mathf.Abs(next.a - target.a) < .004f)
            next = target;
        frame.color = next;
    }
}
