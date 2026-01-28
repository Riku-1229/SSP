using UnityEngine;
using BrainFlow;
using System.Linq;

public class EegDataProvider : MonoBehaviour
{
    // --- BrainFlow 設定 ---
    private BoardShim board;
    // 使用するボードIDを設定（例: Cyton）
    private BoardIds boardId = BoardIds.CYTON_BOARD; 
    private int samplingRate;
    private int[] eegChannels;
    
    // 前頭葉チャンネルのインデックス (Ch1: 0, Ch2: 1と仮定)
    private readonly int channelIndexL = 0; 
    private readonly int channelIndexR = 1;

    // 現在の集中度指標 (外部アクセス用, 0.0〜1.0に正規化)
    [SerializeField]
    private float currentFocusRatio = 0.0f;
    
    // --- 初期化と接続 ---
    void Start()
    {
        try
        {
            // BrainFlowのログを有効化（デバッグ用）
            BoardShim.enable_dev_board_logger(); 

            // デバイス接続パラメータの設定
            BrainFlowInputParams inputParams = new BrainFlowInputParams();
            // ★★★ お使いのデバイスのシリアルポートに必ず変更してください ★★★
            inputParams.serial_port = "COM3"; 
            
            // BoardShimインスタンスの作成
            board = new BoardShim(boardId, inputParams);
            
            // 接続セッションの準備と開始
            board.prepare_session();
            // ファイルへの記録を無効化したい場合は、第2引数を省略または空文字列にします
            board.start_stream(); 

            // 必要な情報の取得
            samplingRate = BoardShim.get_sampling_rate(boardId);
            eegChannels = BoardShim.get_eeg_channels(boardId);
            
            Debug.Log($"BrainFlow Stream Started. Sampling Rate: {samplingRate} Hz");
        }
        catch (BrainFlowException e)
        {
            Debug.LogError($"BrainFlow Initialization Error: {e.Message}");
        }
    }

    // --- データ取得と指標計算 ---
    void Update()
    {
        if (board != null && board.is_prepared())
        {
            int numAvailableSamples = board.get_board_data_count();
            
            // 1秒分のデータが溜まったら処理を行う (samplingRate: 1秒あたりのサンプル数)
            if (numAvailableSamples >= samplingRate) 
            {
                // get_board_data() は取得したデータをバッファから削除します
                double[,] data = board.get_board_data(numAvailableSamples); 
                
                // 集中度を計算し、値を更新
                currentFocusRatio = CalculateFocusRatio(data, samplingRate);
            }
        }
    }

    /// <summary>
    /// 現在の集中度指標を返します (0.0〜1.0)。
    /// </summary>
    public float GetCurrentFocusRatio()
    {
        return currentFocusRatio;
    }

    private double GetBandPower(double[,] data, int channelIndex, int samplingRate, double startFreq, double endFreq)
    {
        // チャンネルインデックスのチェック
        if (channelIndex < 0 || channelIndex >= data.GetLength(0)) return 0.0;

        double[] channelData = DataFilter.get_channel_data(data, channelIndex);
        double[] fftData = DataFilter.perform_fft(channelData, samplingRate, (int)FftParams.HANNING);
        
        // 指定された帯域のパワーを計算
        return DataFilter.get_band_power(fftData, startFreq, endFreq, samplingRate);
    }

    private float CalculateFocusRatio(double[,] data, int samplingRate)
    {
        // 周波数帯域の定義
        const double ALPHA_START = 7.0;
        const double ALPHA_END   = 13.0;
        const double BETA_START  = 13.0;
        const double BETA_END    = 30.0;

        // 左右前頭葉のバンドパワーを取得
        double alphaPowerL = GetBandPower(data, channelIndexL, samplingRate, ALPHA_START, ALPHA_END);
        double betaPowerL  = GetBandPower(data, channelIndexL, samplingRate, BETA_START, BETA_END);
        double alphaPowerR = GetBandPower(data, channelIndexR, samplingRate, ALPHA_START, ALPHA_END);
        double betaPowerR  = GetBandPower(data, channelIndexR, samplingRate, BETA_START, BETA_END);

        // 左右チャンネルの平均値を算出
        double avgAlpha = (alphaPowerL + alphaPowerR) / 2.0;
        double avgBeta  = (betaPowerL + betaPowerR) / 2.0;

        if (avgAlpha > 0)
        {
            float focusRatio = (float)(avgBeta / avgAlpha);
            
            // Focus Ratioを0.0〜1.0に正規化
            // ★★★ 0.1f と 3.0f の範囲は、実際の脳波データを見て調整してください ★★★
            return Mathf.InverseLerp(0.1f, 3.0f, focusRatio); 
        }
        return 0.0f;
    }

    // --- 終了処理 ---
    void OnApplicationQuit()
    {
        if (board != null && board.is_prepared())
        {
            try
            {
                board.stop_stream();
                board.release_session();
                Debug.Log("BrainFlow stream stopped and session released.");
            }
            catch (BrainFlowException e)
            {
                Debug.LogError($"BrainFlow Cleanup Error: {e.Message}");
            }
        }
    }
}