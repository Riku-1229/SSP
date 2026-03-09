using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ConcentrationGraph : MonoBehaviour
{
    public BrainWaveReceiver receiver; // Pythonからのデータを受け取るスクリプト
    public int maxPoints = 100;        // グラフに表示する点の数
    public float xSpacing = 0.5f;      // 点と点の間隔
    public float yScale = 0.05f;       // 集中度(0-100)をUnityの高さに変換する倍率

    private LineRenderer lineRenderer;
    private float[] values;
    private int currentIndex = 0;

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = maxPoints;
        values = new float[maxPoints];

        // グラフの見た目設定（お好みで）
        lineRenderer.startWidth = 0.1f;
        lineRenderer.endWidth = 0.1f;
        lineRenderer.useWorldSpace = false;
    }

    void Update()
    {
        if (receiver == null) return;

        // 1. データを配列に格納（左へシフト）
        for (int i = 0; i < maxPoints - 1; i++)
        {
            values[i] = values[i + 1];
        }
        values[maxPoints - 1] = receiver.attention;

        // 2. LineRendererの座標を更新
        for (int i = 0; i < maxPoints; i++)
        {
            float x = i * xSpacing;
            float y = values[i] * yScale;
            lineRenderer.SetPosition(i, new Vector3(x, y, 0));
        }
    }
}