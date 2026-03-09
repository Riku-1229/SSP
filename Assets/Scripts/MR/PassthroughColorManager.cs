using UnityEngine;

public class PassthroughColorManager : MonoBehaviour
{
    [SerializeField] private OVRPassthroughLayer passthroughLayer;
    [SerializeField] private float changeSpeed = 1.0f;

    // 左手用：全体のトーン
    private int leftSelected = 0;
    private float brightness = 0f, contrast = 0f, saturation = 0f;
    private bool leftIsSelecting = false;

    // 右手用：エッジ＆コア
    private int rightSelected = 0;
    private Color currentEdgeColor = Color.white;
    private bool rightIsSelecting = false;

    void Start() {
        if (passthroughLayer == null) passthroughLayer = GetComponent<OVRPassthroughLayer>();
        passthroughLayer.colorMapEditorType = OVRPassthroughLayer.ColorMapEditorType.ColorAdjustment;
        passthroughLayer.edgeRenderingEnabled = true;
        ApplySettings();
    }

    void Update() {
        HandleLeft();
        HandleRight();
    }

    private void HandleLeft() {
        Vector2 stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
        if (Mathf.Abs(stick.x) > 0.7f && !leftIsSelecting) {
            leftSelected = (stick.x > 0) ? (leftSelected + 1) % 3 : (leftSelected + 2) % 3;
            leftIsSelecting = true;
        } else if (Mathf.Abs(stick.x) < 0.2f) leftIsSelecting = false;

        if (Mathf.Abs(stick.y) > 0.1f) {
            float amt = stick.y * changeSpeed * Time.deltaTime;
            if (leftSelected == 0) brightness = Mathf.Clamp(brightness + amt, -1f, 1f);
            else if (leftSelected == 1) contrast = Mathf.Clamp(contrast + amt, -1f, 1f);
            else if (leftSelected == 2) saturation = Mathf.Clamp(saturation + amt, -1f, 1f);
            ApplySettings();
        }
    }

    private void HandleRight() {
        Vector2 stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch);
        if (Mathf.Abs(stick.x) > 0.7f && !rightIsSelecting) {
            rightSelected = (stick.x > 0) ? (rightSelected + 1) % 3 : (rightSelected + 2) % 3;
            rightIsSelecting = true;
        } else if (Mathf.Abs(stick.x) < 0.2f) rightIsSelecting = false;

        if (Mathf.Abs(stick.y) > 0.1f) {
            float amt = stick.y * changeSpeed * Time.deltaTime;
            if (rightSelected == 0) currentEdgeColor.r = Mathf.Clamp01(currentEdgeColor.r + amt);
            else if (rightSelected == 1) currentEdgeColor.g = Mathf.Clamp01(currentEdgeColor.g + amt);
            else if (rightSelected == 2) currentEdgeColor.b = Mathf.Clamp01(currentEdgeColor.b + amt);
            ApplySettings();
        }
    }

    private void ApplySettings() {
        passthroughLayer.SetBrightnessContrastSaturation(brightness, contrast, saturation);
        passthroughLayer.edgeColor = currentEdgeColor;
    
        float intensity = Mathf.InverseLerp(-1f, 1f, saturation);
        
    }
}