using UnityEngine;

public class PassthroughDynamicBrainEffect : MonoBehaviour
{
    public BrainWaveReceiver receiver; // Pythonからのデータ受信
    public OVRPassthroughLayer passthroughLayer;

    [Header("Smoothing Settings")]
    public float lerpSpeed = 2.0f; // 色の変化のなめらかさ

    private float currentSaturation = 0f;
    private float currentBrightness = 0f;
    private float currentContrast = 0f;

    void Update()
    {
        if (receiver == null || passthroughLayer == null) return;

        // 集中度 (0.0 to 1.0)
        float att = receiver.attention / 100f;

        // --- 1. 集中度に基づくターゲット値の計算 ---
        
        // 彩度 (Saturation): 0%でモノクロ(-1.0)、70%で標準(0.0)、100%で鮮やか(1.0)
        float targetSat = (att < 0.7f) 
            ? Mathf.Lerp(-1.0f, 0.0f, att / 0.7f) 
            : Mathf.Lerp(0.0f, 1.0f, (att - 0.7f) / 0.3f);

        // コントラスト (Contrast): 80%を超えたら強調を開始
        float targetCon = (att > 0.8f) ? Mathf.Lerp(0.0f, 0.4f, (att - 0.8f) / 0.2f) : 0.0f;

        // 明るさ (Brightness): 集中に合わせて少しだけクリアに
        float targetBri = Mathf.Lerp(-0.1f, 0.05f, att);

        // --- 2. 瞬き検知 (Blink) によるフラッシュ演出 ---
        if (receiver.isBlink)
        {
            // 瞬いた瞬間だけ明るさをブースト
            currentBrightness = 0.4f; 
        }

        // --- 3. なめらかな遷移 (Lerp) ---
        currentSaturation = Mathf.Lerp(currentSaturation, targetSat, Time.deltaTime * lerpSpeed);
        currentBrightness = Mathf.Lerp(currentBrightness, targetBri, Time.deltaTime * lerpSpeed);
        currentContrast = Mathf.Lerp(currentContrast, targetCon, Time.deltaTime * lerpSpeed);

        // --- 4. パススルーレイヤーへの適用 ---
        passthroughLayer.colorMapEditorSaturation = currentSaturation;
        passthroughLayer.colorMapEditorBrightness = currentBrightness;
        passthroughLayer.colorMapEditorContrast = currentContrast;
        
        // 常にカスタムカラー制御を有効にする
        passthroughLayer.colorMapEditorType = OVRPassthroughLayer.ColorMapEditorType.GrayscaleToColor;
    }
}