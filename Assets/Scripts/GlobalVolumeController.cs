using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public class GlobalVolumeController : MonoBehaviour
{
    // --- 参照設定 ---
    
    // EegDataProvider スクリプトへの参照 (Inspectorで設定)
    public EegDataProvider dataProvider; 

    private PostProcessVolume volume; 
    private ColorAdjustments colorAdjustments = null;
    private Bloom bloom = null;
    
    // --- マッピング設定 ---
    [Header("Color Adjustments Mapping")]
    public float transitionSpeed = 5.0f; // 変化の滑らかさ

    // 集中度 Low (リラックス) 時の設定
    public float lowHue = -50f;     // 青緑系
    public float lowSaturation = -30f; // 低彩度

    // 集中度 High (集中/興奮) 時の設定
    public float highHue = 30f;     // 赤系
    public float highSaturation = 20f; // 高彩度

    [Header("Bloom Mapping")]
    public float lowBloomIntensity = 0.5f;
    public float highBloomIntensity = 5.0f;

    // --- 初期化 ---
    void Start()
    {
        volume = GetComponent<PostProcessVolume>();

        if (volume != null && volume.profile != null)
        {
            // Volume Profileから必要なエフェクトの設定を取得
            volume.profile.TryGetSettings(out colorAdjustments);
            volume.profile.TryGetSettings(out bloom);
        }
        
        if (colorAdjustments == null || bloom == null)
        {
            Debug.LogError("Post Processing VolumeのColor Adjustments または Bloom が見つかりません。Volume Profileに設定されているか確認してください。");
        }
        
        if (dataProvider == null)
        {
            Debug.LogError("EegDataProviderが設定されていません。Inspectorで設定してください。");
        }
    }

    // --- 環境更新 ---
    void Update()
    {
        if (dataProvider != null && colorAdjustments != null && bloom != null)
        {
            // EegDataProviderから正規化された Focus Ratio を取得 (0.0〜1.0)
            float focusRatio = dataProvider.GetCurrentFocusRatio(); 
            
            // 取得した集中度に基づいて環境を更新
            UpdateGlobalEnvironment(focusRatio);
        }
    }
    
    private void UpdateGlobalEnvironment(float ratio)
    {
        // 1. Color Adjustments (色相と彩度の調整)
        float targetHue = Mathf.Lerp(lowHue, highHue, ratio);
        float targetSaturation = Mathf.Lerp(lowSaturation, highSaturation, ratio);
        
        // Lerp（線形補間）で目標値へスムーズに変化
        colorAdjustments.hueShift.value = Mathf.Lerp(colorAdjustments.hueShift.value, targetHue, Time.deltaTime * transitionSpeed);
        colorAdjustments.saturation.value = Mathf.Lerp(colorAdjustments.saturation.value, targetSaturation, Time.deltaTime * transitionSpeed);

        // 2. Bloom (光の滲み調整)
        float targetBloomIntensity = Mathf.Lerp(lowBloomIntensity, highBloomIntensity, ratio);
        
        // Lerpで目標値へスムーズに変化
        bloom.intensity.value = Mathf.Lerp(bloom.intensity.value, targetBloomIntensity, Time.deltaTime * transitionSpeed);
    }
}