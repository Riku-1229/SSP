using UnityEngine;

public class EmotionCore : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private MeshRenderer coreRenderer;
    [SerializeField] private Light coreLight;

    [Header("Initial Setup")]
    [SerializeField] private float distanceFromCamera = 1.0f; // HMDから離す距離（m）
    [SerializeField] private float heightOffset = 1.0f;      // 視界のど真ん中から少し下げる

    [Header("Base Motion")]
    [SerializeField] private float baseRotateSpeed = 20f;
    [SerializeField] private float basePulseSpeed = 1.2f;
    [SerializeField] private float basePulseAmount = 0.08f;

    private Material coreMaterial;
    private float currentIntensity = 0.5f; 
    private Color currentColor = Color.white;

    void Start()
    {
        if (coreRenderer != null)
        {
            coreMaterial = coreRenderer.material;
            coreMaterial.EnableKeyword("_EMISSION");
        }

        // --- アプリ起動時にHMDの正面へ配置 ---
        SetInitialPosition();
    }

    private void SetInitialPosition()
    {
        // メインカメラ（HMD）の現在の位置と向きを取得
        Transform camTransform = Camera.main.transform;

        // カメラの位置 ＋ (向いている方向 × 距離) ＋ 高さ調整
        Vector3 targetPos = camTransform.position + (camTransform.forward * distanceFromCamera);
        targetPos.y += heightOffset;

        transform.position = targetPos;

        // コアをカメラの方に向かせる
        transform.LookAt(camTransform.position);
    }

    public void UpdateCoreVisuals(float intensity, Color color)
    {
        currentIntensity = intensity;
        currentColor = new Color(color.r, color.g, color.b, 1f);
    }

    void Update()
    {
        // 常に回転と脈動を続ける
        ApplyCoreAnimation();
    }

    private void ApplyCoreAnimation()
    {
        float rot = (baseRotateSpeed + currentIntensity * 350f) * Time.deltaTime;
        transform.Rotate(Vector3.up, rot);
        transform.Rotate(Vector3.right, rot * 0.4f);

        float speed = basePulseSpeed + currentIntensity * 6f;
        float amount = basePulseAmount + currentIntensity * 0.25f;
        float wave = Mathf.Sin(Time.time * speed);
        
        transform.localScale = Vector3.one * (1.0f + wave * amount);

        if (coreMaterial != null)
        {
            coreMaterial.SetColor("_BaseColor", currentColor);
            float emissionWave = (1.2f + wave * 0.4f) * (currentIntensity * 6f + 0.5f);
            coreMaterial.SetColor("_EmissionColor", currentColor * emissionWave);
        }

        if (coreLight != null)
        {
            coreLight.color = currentColor;
            coreLight.intensity = (1.0f + wave * 0.3f) * (currentIntensity * 3f + 0.2f);
        }
    }
}