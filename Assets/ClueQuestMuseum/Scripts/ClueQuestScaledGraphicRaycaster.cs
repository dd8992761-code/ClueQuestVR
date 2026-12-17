using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ClueQuestScaledGraphicRaycaster : GraphicRaycaster
{
    public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
    {
        if (PlayerPrefs.GetInt("CQ_ControlMode", 0) != 0)
        {
            base.Raycast(eventData, resultAppendList);
            return;
        }

        Camera cameraForRay = eventCamera;
        if (cameraForRay == null || Screen.width <= 0 || Screen.height <= 0)
        {
            base.Raycast(eventData, resultAppendList);
            return;
        }

        Vector2 original = eventData.position;
        Rect pixelRect = cameraForRay.pixelRect;
        eventData.position = new Vector2(
            pixelRect.x + original.x * pixelRect.width / Screen.width,
            pixelRect.y + original.y * pixelRect.height / Screen.height);
        base.Raycast(eventData, resultAppendList);
        eventData.position = original;
    }
}