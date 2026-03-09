using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

public class BrainWaveReceiver : MonoBehaviour
{
    Thread receiveThread;
    UdpClient client;
    public int port = 5005;

    [Header("Brain Data")]
    public int attention;
    public bool isBlink;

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

                // "attention,blink" の形式をパース
                string[] values = text.Split(',');
                if (values.Length == 2)
                {
                    attention = int.Parse(values[0]);
                    isBlink = values[1] == "1";
                }
            }
            catch (Exception e) { Debug.LogError(e.ToString()); }
        }
    }

    void Update()
    {
        // ここで受け取った数値を使ってUnityの演出を変える
        if (isBlink)
        {
            Debug.Log("Unity: まばたきを検知しました！");
            // 例: 瞬きで色を変えるなど
        }
    }

    void OnApplicationQuit()
    {
        if (receiveThread != null) receiveThread.Abort();
        client.Close();
    }
}