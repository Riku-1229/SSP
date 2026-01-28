using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using brainflow;
using brainflow.math;

public class BrainFlowVolumeController : MonoBehaviour
{
    // 💡 Inspectorで設定するパラメータ
    [Header("BrainFlow Settings")]
    [Tooltip("使用するEEGボードのID (例: SYNTHETIC_BOARD = 0)")]
    public int boardId = (int)BoardIds.SYNTHETIC_BOARD;
    [Tooltip("処理に使用するEEGチャンネルインデックス (0, 1, 2...)")]
    public int targetEegChannelIndex = 0;
    [Tooltip("ボードのシリアルポート (例: COM3)")]
    public string serialPort = "";

    [Header("Processing Settings")]
    [Tooltip("データを処理する間隔 (秒)。メモリ負荷軽減のため、1.0秒以下推奨。")]
    public float processIntervalSeconds = 0.5f; // 0.5秒ごとに処理
    [Tooltip("周波数分析に必要なデータ長の最小値。これ以下だと処理をスキップ。")]
    public int minRequiredDataLength = 256;
    [Tooltip("PSD計算に使うFFTサイズの最小値 (nfftの最低保証)。")]
    public int minNfftSize = 64;

    [Header("Volume Control Settings")]
    public Volume globalVolume;
    [Tooltip("ベータ波パワーの最小値 (リラックス時)")]
    public float minBetaPower = 0.5f;
    [Tooltip("ベータ波パワーの最大値 (集中時)")]
    public float maxBetaPower = 3.0f;

    [Header("Color Filter Settings")]
    [Tooltip("リラックスしていると判定された時の色 (低ベータ波パワー)")]
    public Color relaxationColor = Color.white;
    [Tooltip("集中していると判定された時の色 (高ベータ波パワー)")]
    public Color focusColor = Color.blue;

    // 内部変数
    private BoardShim boardShim = null;
    private int samplingRate;
    private ColorAdjustments colorAdjustments;
    private int[] eegChannels;
    private Coroutine dataProcessCoroutine;

    void Start()
    {
        InitializeBrainFlow();
        InitializeVolume();

        // データの取得と処理をコルーチンで定期実行する
        if (boardShim != null)
        {
            dataProcessCoroutine = StartCoroutine(ProcessDataLoop());
        }
    }

    // Update() は無効化 (処理はコルーチンで行う)
    // void Update() {} 

    // --- データ処理ループをコルーチンで実装 ---
    private IEnumerator ProcessDataLoop()
    {
        while (true)
        {
            if (boardShim != null && boardShim.is_prepared())
            {
                UpdateEEGAndVolume();
            }
            yield return new WaitForSeconds(processIntervalSeconds);
        }
    }

    void OnApplicationQuit()
    {
        if (dataProcessCoroutine != null)
        {
            StopCoroutine(dataProcessCoroutine);
        }
        ShutdownBrainFlow();
    }

    // --- BrainFlow 初期化 ---
    private void InitializeBrainFlow()
    {
        BoardShim.enable_dev_board_logger();
        BrainFlowInputParams inputParams = new BrainFlowInputParams();

        if (!string.IsNullOrEmpty(serialPort))
        {
            inputParams.serial_port = serialPort;
        }

        try
        {
            boardShim = new BoardShim(boardId, inputParams);
            boardShim.prepare_session();

            samplingRate = BoardShim.get_sampling_rate(boardId);
            eegChannels = BoardShim.get_eeg_channels(boardId);

            if (targetEegChannelIndex < 0 || targetEegChannelIndex >= eegChannels.Length)
            {
                Debug.LogError($"Target EEG Channel Index {targetEegChannelIndex} is out of bounds. Using the first channel (Index 0).");
                targetEegChannelIndex = 0;
            }

            boardShim.start_stream();
            Debug.Log($"BrainFlow stream started. Sampling Rate: {samplingRate}Hz.");
        }
        catch (Exception e)
        {
            Debug.LogError("Error starting BrainFlow: " + e.Message);
            boardShim = null;
        }
    }

    // --- Volume 初期化 ---
    private void InitializeVolume()
    {
        if (globalVolume == null)
        {
            Debug.LogError("Global Volume is not assigned.");
            return;
        }

        if (globalVolume.profile.TryGet<ColorAdjustments>(out colorAdjustments))
        {
            colorAdjustments.colorFilter.overrideState = true;
        }
        else
        {
            Debug.LogError("Color Adjustments not found in Volume Profile.");
        }
    }

    // --- EEGデータ取得とVolume更新 (Update()ではなくコルーチンから呼び出される) ---
    private void UpdateEEGAndVolume()
    {
        // ★ 修正点1: get_board_data()を使用し、バッファ全体を取得後クリアすることでメモリを解放する
        double[,] data = boardShim.get_board_data();

        int actualDataLength = data.GetLength(1);

        Debug.Log($"Actual Data Length L: {actualDataLength}");

        // データがゼロでないこと、および最小要件を満たすかチェック
        if (actualDataLength == 0 || actualDataLength < minRequiredDataLength)
        {
            return;
        }

        // --- データ処理開始 ---

        int channelIndex = eegChannels[targetEegChannelIndex];

        // ベータ波パワーを計算 (実際のデータ長Lを渡す)
        double betaPower = GetBetaPower(data, channelIndex, samplingRate, actualDataLength);

        // ベータ波パワーを正規化 (0.0 〜 1.0)
        float normalizedPower = Mathf.InverseLerp(
            minBetaPower,
            maxBetaPower,
            (float)betaPower
        );
        Debug.Log($"✅ Processing Success: BetaPower={betaPower:F2}, Normalized={normalizedPower:F2}");
        // Color Filterの適用
        Color targetColor = Color.Lerp(relaxationColor, focusColor, normalizedPower);

        // 現在の色からターゲット色へ滑らかに変化させる
        colorAdjustments.colorFilter.value = Color.Lerp(
            colorAdjustments.colorFilter.value,
            targetColor,
            Time.deltaTime * 5f
        );
    }

    // --- ベータ波パワーの計算 (L=actualDataLength を引数として受け取る) ---
    private double GetBetaPower(double[,] data, int channelIndex, int samplingRate, int L)
    {
        // 1. ノイズ除去 (Detrending)
        // GetRow() の呼び出しで OutOfMemoryException が発生していたため、Lが巨大な値になることは避ける
        double[] eegData = DataFilter.detrend(data.GetRow(channelIndex), (int)DetrendOperations.CONSTANT);

        // 2. nfftの計算 (データ長 L に基づく)
        int nfft = DataFilter.get_nearest_power_of_two(L);

        // Lがnfftより小さい場合、nfftをL以下にする
        if (nfft > L)
        {
            nfft /= 2;
        }

        // nfftの最小値を保証 (INVALID_ARGUMENTS_ERROR:13対策)
        if (nfft < minNfftSize && L >= minNfftSize)
        {
            nfft = minNfftSize;
        }
        else if (nfft < 16)
        {
            // 極端に小さいnfftを避けるための最終ガード
            nfft = 16;
        }

        // 3. PSD計算
        Tuple<double[], double[]> psd = DataFilter.get_psd_welch(
            eegData,
            nfft,
            nfft / 2, // overlapはnfftの半分
            samplingRate,
            (int)WindowOperations.HANNING
        );

        // 4. Beta波パワー計算
        double betaPower = DataFilter.get_band_power(psd, 14.0, 30.0);

        return betaPower;
    }

    // --- BrainFlow 終了処理 ---
    private void ShutdownBrainFlow()
    {
        if (boardShim != null && boardShim.is_prepared())
        {
            try
            {
                boardShim.release_session();
                Debug.Log("BrainFlow session released.");
            }
            catch (Exception e)
            {
                Debug.LogError("Error during BrainFlow shutdown: " + e.Message);
            }
        }
    }
}