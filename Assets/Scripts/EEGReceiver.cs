using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI; // UIを使う場合

public class EEGReceiver : MonoBehaviour
{
    Thread receiveThread;
    UdpClient client;
    public int port = 5005;

    [Header("Values from Python")]
    public float alpha;
    public float beta;
    public float focus;

    [Header("UI Reference")]
    public TextMeshProUGUI uiText;

    void Start()
    {
        receiveThread = new Thread(new ThreadStart(ReceiveData));
        receiveThread.IsBackground = true;
        receiveThread.Start();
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

                string[] parts = text.Split(',');
                if (parts.Length == 3)
                {
                    alpha = float.Parse(parts[0]);
                    beta = float.Parse(parts[1]);
                    focus = float.Parse(parts[2]);
                }
            }
            catch (Exception e) { Debug.LogError(e.ToString()); }
        }
    }

    void Update()
    {
        // UIテキストを更新
        if (uiText != null)
        {
            uiText.text = $"Alpha: {alpha:F2}\nBeta: {beta:F2}\nFocus: {focus:F2}";
        }

        // ここでボールを浮かせるなどの演出を行う
        // transform.localPosition = new Vector3(0, focus * 0.5f, 0);
    }

    void OnApplicationQuit()
    {
        if (receiveThread != null) receiveThread.Abort();
        if (client != null) client.Close();
    }
}