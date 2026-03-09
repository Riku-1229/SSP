using UnityEngine;
using UnityEngine.UI;

public class ConcentrationDotUI : MonoBehaviour
{
    public BrainWaveReceiver receiver; // Pythonデータ受信スクリプト
    public RectTransform dotRect;      // 上下させる「点」のRectTransform
    public float graphHeight = 200f;   // 動き回る範囲（背景の棒の高さ）
    public float smoothSpeed = 10f;    // 動きのなめらかさ

    private float targetY;

    void Update()
    {
        if (receiver == null || dotRect == null) return;

        // 1. 集中度(0-100)を座標(0-graphHeight)に変換
        // 下端を0、上端をgraphHeightとする
        targetY = (receiver.attention / 100f) * graphHeight;

        // 2. なめらかに移動（ガタガタする脳波をマイルドに見せる）
        float smoothedY = Mathf.Lerp(dotRect.anchoredPosition.y, targetY, Time.deltaTime * smoothSpeed);
        dotRect.anchoredPosition = new Vector2(dotRect.anchoredPosition.x, smoothedY);

        // 3. 集中度に合わせて色を変える（演出）
        Color dotColor = Color.Lerp(Color.white, Color.cyan, receiver.attention / 100f);
        dotRect.GetComponent<Image>().color = dotColor;

        // 4. 瞬きした時に点を一瞬大きくする（フィードバック）
        if (receiver.isBlink)
        {
            dotRect.localScale = Vector3.one * 1.5f;
        }
        else
        {
            dotRect.localScale = Vector3.Lerp(dotRect.localScale, Vector3.one, Time.deltaTime * 5f);
        }
    }
}