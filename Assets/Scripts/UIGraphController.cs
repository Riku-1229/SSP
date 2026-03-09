using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIGraphController : MonoBehaviour
{
    public BrainWaveReceiver receiver; // Pythonデータ受信スクリプト
    public GameObject barPrefab;       // 棒グラフ用のImageプレハブ
    public int maxBars = 50;           // 表示する棒の数
    public float spacing = 4f;         // 棒同士の間隔
    public Color highAttentionColor = Color.cyan;
    public Color lowAttentionColor = Color.gray;

    private List<RectTransform> bars = new List<RectTransform>();
    private float[] valueHistory;

    void Start()
    {
        valueHistory = new float[maxBars];

        // 指定した数だけ棒を生成して並べる
        for (int i = 0; i < maxBars; i++)
        {
            GameObject obj = Instantiate(barPrefab, transform);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(i * spacing, 0);
            bars.Add(rt);
        }
    }

    void Update()
    {
        if (receiver == null) return;

        // 1. 履歴をシフトして最新値を格納
        for (int i = 0; i < maxBars - 1; i++)
        {
            valueHistory[i] = valueHistory[i + 1];
        }
        valueHistory[maxBars - 1] = receiver.attention;

        // 2. UIの各棒の高さを更新
        for (int i = 0; i < maxBars; i++)
        {
            float val = valueHistory[i];
            // 高さを集中度(0-100)に合わせる
            bars[i].sizeDelta = new Vector2(bars[i].sizeDelta.x, val);
            
            // 集中度が高いほど明るい色にする
            bars[i].GetComponent<Image>().color = Color.Lerp(lowAttentionColor, highAttentionColor, val / 100f);
        }

        // 3. 瞬きした瞬間にグラフ全体を一瞬光らせる（視覚的フィードバック）
        if (receiver.isBlink)
        {
            FlashGraph();
        }
    }

    void FlashGraph()
    {
        foreach (var bar in bars)
        {
            bar.GetComponent<Image>().color = Color.white;
        }
    }
}