using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public class MRBrainwaveController : MonoBehaviour
{
    [Header("UDP Settings")]
    public int port = 5005;
    UdpClient client;
    Thread receiveThread;

    [Header("Parsed Metrics (Read Only)")]
    public bool isBlinking;
    public float heartRate;
    public float focusScore;
    public float alphaPower, betaPower, gammaPower, deltaPower;

    [Header("MR References")]
    public OVRPassthroughLayer passthroughLayer;
    public Material screenEffectMaterial; // シャープネス制御用マテリアル

    [Header("Visual Elements")]
    public GameObject pulseObject;
    public ParticleSystem blinkEffect;

    [Header("Gradient Settings")]
    public float colorChangeSpeed = 0.5f;
    private Color[] calmColors = { Color.blue, Color.cyan, Color.green };
    private Color[] intenseColors = { Color.red, new Color(1f, 0.5f, 0f), Color.yellow };

    // 内部パラメータ
    private float currentBrightness, currentContrast, currentSaturation, currentSharpness;

    void Start()
    {
        receiveThread = new Thread(new ThreadStart(ReceiveData));
        receiveThread.IsBackground = true;
        receiveThread.Start();

        if (passthroughLayer != null)
        {
            passthroughLayer.edgeRenderingEnabled = true;
            // カラー調整モードを有効化（Brightness/Contrast用）
            passthroughLayer.colorMapEditorType = OVRPassthroughLayer.ColorMapEditorType.ColorAdjustment;
        }
    }

    private void ReceiveData()
    {
        client = new UdpClient(port);
        while (true)
        {
            try
            {
                IPEndPoint anyIP = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = client.Receive(ref anyIP);
                string text = Encoding.UTF8.GetString(data);
                string[] v = text.Split(',');

                if (v.Length == 7)
                {
                    isBlinking = v[0] == "1";
                    heartRate = float.Parse(v[1]);
                    focusScore = float.Parse(v[2]);
                    deltaPower = float.Parse(v[3]);
                    alphaPower = float.Parse(v[4]);
                    betaPower = float.Parse(v[5]);
                    gammaPower = float.Parse(v[6]);
                }
            }
            catch (System.Exception e) { Debug.LogWarning(e.Message); }
        }
    }

    void Update()
    {
        ApplyMREffects();
    }

    void ApplyMREffects()
    {
        // 1. 瞬きフラッシュ
        if (isBlinking && blinkEffect != null && !blinkEffect.isPlaying) blinkEffect.Play();

        // 2. 心拍パルス
        if (pulseObject != null)
        {
            float beatInterval = 60f / Mathf.Max(heartRate, 40f);
            float pulse = Mathf.PingPong(Time.time / beatInterval, 0.2f);
            pulseObject.transform.localScale = Vector3.one * (1.0f + pulse);
        }

        // 3. パススルー調整 (Brightness, Contrast, Saturation)
        if (passthroughLayer != null)
        {
            // リラックス(Alpha)で明るく、集中(Focus)でコントラストと彩度をアップ
            float targetBrightness = Mathf.Clamp(alphaPower / 100f, -0.2f, 0.3f);
            float targetContrast = Mathf.InverseLerp(0.5f, 4.0f, focusScore);
            float targetSaturation = Mathf.InverseLerp(0.5f, 4.0f, focusScore) * 1.0f;

            currentBrightness = Mathf.Lerp(currentBrightness, targetBrightness, Time.deltaTime);
            currentContrast = Mathf.Lerp(currentContrast, targetContrast, Time.deltaTime);
            currentSaturation = Mathf.Lerp(currentSaturation, targetSaturation, Time.deltaTime);

            passthroughLayer.SetBrightnessContrastSaturation(currentBrightness, currentContrast, currentSaturation);

            // 4. エッジカラーのグラデーションループ
            UpdateEdgeGradient();
        }

        // 5. シャープネス (Material)
        if (screenEffectMaterial != null)
        {
            float targetSharp = Mathf.InverseLerp(10f, 60f, betaPower) * 2.0f;
            currentSharpness = Mathf.Lerp(currentSharpness, targetSharp, Time.deltaTime);
            screenEffectMaterial.SetFloat("_Sharpness", currentSharpness);
        }
    }

    private void UpdateEdgeGradient()
    {
        float t = Mathf.PingPong(Time.time * colorChangeSpeed, 1.0f);
        Color targetColor;

        // Alpha(リラックス)が一定値以上なら癒やし系、低ければ警告系
        if (alphaPower > 30f) 
        {
            targetColor = GetGradientColor(calmColors, t);
        }
        else 
        {
            targetColor = GetGradientColor(intenseColors, t);
        }

        passthroughLayer.edgeColor = Color.Lerp(passthroughLayer.edgeColor, targetColor, Time.deltaTime);
    }

    private Color GetGradientColor(Color[] colors, float t)
    {
        if (colors.Length < 2) return colors[0];
        float scaledT = t * (colors.Length - 1);
        int idx = Mathf.FloorToInt(scaledT);
        return Color.Lerp(colors[idx], colors[Mathf.Min(idx + 1, colors.Length - 1)], scaledT - idx);
    }

    void OnApplicationQuit()
    {
        if (receiveThread != null) receiveThread.Abort();
        if (client != null) client.Close();
    }
}