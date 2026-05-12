using UnityEngine;

public class DebugClick : MonoBehaviour
{
    void OnMouseDown()
    {
        Debug.Log($"Clicked on: {gameObject.name}");
    }

    void OnMouseDrag()
    {
        Debug.Log($"Dragging: {gameObject.name}");
    }
}