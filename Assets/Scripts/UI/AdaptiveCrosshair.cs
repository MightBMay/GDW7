using Sirenix.OdinInspector;
using UnityEngine;





public enum CrosshairMode {
    Cross,
    Circle, 
    Off
}

/// <summary>
/// Creates screen space crosshair that matches the weapon's spread.
/// </summary>
public class AdaptiveCrosshair : MonoBehaviour {


    [SerializeField] float smoothing = 15;

    Vector2 _currentSpread;


    public Vector2 TargetSpread;

    [SerializeField] CrosshairMode crosshairMode = CrosshairMode.Cross;
    public CrosshairMode Mode {
        get => crosshairMode;
        set {
            crosshairMode = value;
            SetCrosshairType(value);
        }
    }

    [FoldoutGroup("References"), SerializeField] Player player;
    [FoldoutGroup("References"), SerializeField] Camera camera;
    [FoldoutGroup("References"), SerializeField] Canvas parentCanvas;

    // 4 images that make up the n/s/e/w ticks on the crosshair.
    [FoldoutGroup("References/Crosshair"), SerializeField] RectTransform markTop;
    [FoldoutGroup("References/Crosshair"), SerializeField] RectTransform markBottom;
    [FoldoutGroup("References/Crosshair"), SerializeField] RectTransform markLeft;
    [FoldoutGroup("References/Crosshair"), SerializeField] RectTransform markRight;

    // some weapons may want just a circular ring, typically a shotgun or multi pellet weapon.
    [FoldoutGroup("References/Crosshair"), SerializeField] RectTransform circleRing;



    private void Start() {
        if (camera == null) camera = Camera.main;
        if (player == null) player = GetComponentInParent<Player>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();

        SetCrosshairType(crosshairMode);
    }



    private void LateUpdate() {
        if (camera == null) return; // should never happen since we default to main in Start(), but just in case.


        if (smoothing > 0f) { // lerp if we have a set smoothing value.
            float t = 1 - Mathf.Exp(-smoothing * Time.deltaTime);
            _currentSpread.x = Mathf.Lerp(_currentSpread.x, TargetSpread.x, t);
            _currentSpread.y= Mathf.Lerp(_currentSpread.y, TargetSpread.x, t);
        } else { // otherwise just snap to the current size.

            _currentSpread.x = TargetSpread.x;
            _currentSpread.y = TargetSpread.x;
        }

        Vector2 offsetPx = SpreadDegreesToPixels(_currentSpread);
        Vector2 offsetLocal = PixelsToCanvasLocal(offsetPx);


        ApplyToVisuals(offsetLocal);


    }

    /// <summary>
    /// Converts +/- degree offsets into screen space 
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <returns></returns>
    Vector2 SpreadDegreesToPixels(Vector2 currentSpread) {

        float screenHeight = Screen.height;
        float vFovRad = camera.fieldOfView * Mathf.Deg2Rad;
        float focalLengthpx = (screenHeight * 0.5f) / Mathf.Tan(vFovRad * 0.5f);


        float halfXRad = (currentSpread.x * 0.5f) * Mathf.Deg2Rad;
        float halfYRad = (currentSpread.y * 0.5f) * Mathf.Deg2Rad;


        float offsetX = focalLengthpx * Mathf.Tan(halfXRad);
        float offsetY = focalLengthpx * Mathf.Tan(halfYRad);

        return new Vector2(offsetX, offsetY);

    }



    Vector2 PixelsToCanvasLocal(Vector2 pixelOffset) {
        float scale = (parentCanvas != null) ? parentCanvas.scaleFactor : 1;
        return pixelOffset / Mathf.Max(scale, 0.0001f); // set a minimum value for the canvas scale .
    }

    void SetCrosshairType(CrosshairMode mode) {
        SetActiveIfAssigned(markTop, false);
        SetActiveIfAssigned(markBottom, false);
        SetActiveIfAssigned(markLeft, false);
        SetActiveIfAssigned(markRight, false);
        SetActiveIfAssigned(circleRing, false);

        switch (mode) {
            case CrosshairMode.Cross:
                SetActiveIfAssigned(markTop);
                SetActiveIfAssigned(markBottom);
                SetActiveIfAssigned(markLeft);
                SetActiveIfAssigned(markRight);
                break;

            case CrosshairMode.Circle:
                SetActiveIfAssigned(circleRing);
                break;

            case CrosshairMode.Off:
                break;
        }

        // used to set the respective crosshair UI elements to their correct activity.
        void SetActiveIfAssigned(RectTransform t, bool active = true) {
            if (t != null && t.gameObject.activeSelf != active)
            t.gameObject.SetActive(active);
        }

    }
    private void ApplyToVisuals(Vector2 offset) {
        bool cross = crosshairMode == CrosshairMode.Cross;
        bool circle = crosshairMode == CrosshairMode.Circle;
        switch (crosshairMode) {

            case CrosshairMode.Cross:
                if (markTop) markTop.anchoredPosition = new Vector2(0f, offset.y);
                if (markBottom) markBottom.anchoredPosition = new Vector2(0f, -offset.y);
                if (markLeft) markLeft.anchoredPosition = new Vector2(-offset.x, 0f);
                if (markRight) markRight.anchoredPosition = new Vector2(offset.x, 0f);
                break;


            case CrosshairMode.Circle:
                // Ellipse radii match the spread on each axis.
                circleRing.sizeDelta = new Vector2(offset.x * 2f, offset.y * 2f);
                break;
        }

    }


}
