using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // UI（Text）用
using brainflow;
using brainflow.math;

public class BrainFlowUI : MonoBehaviour
{
    private BoardShim board_shim = null;
    private int sampling_rate = 0;
    private int[] eeg_channels;

    [Header("UI Settings")]
    public Text alphaValueText;
    public Text betaValueText;
    public Slider alphaSlider; // スライダーもあると視覚的にわかりやすいです

    [Header("Analysis Settings")]
    public int targetChannelIndex = 1; // Synthetic Boardの場合: 1=Alpha, 2=Betaが強い

    void Start()
    {
        try
        {
            // ボードの設定
            BrainFlowInputParams input_params = new BrainFlowInputParams();
            int board_id = (int)BoardIds.SYNTHETIC_BOARD;
            board_shim = new BoardShim(board_id, input_params);
            board_shim.prepare_session();
            board_shim.start_stream();
            
            sampling_rate = BoardShim.get_sampling_rate(board_id);
            eeg_channels = BoardShim.get_eeg_channels(board_id);
            
            Debug.Log("Brainflow initialized");
        }
        catch (BrainFlowError e) { Debug.Log(e); }
    }

    void Update()
    {
        if (board_shim == null) return;

        // 最新の4秒分のデータを取得
        int n_samples = sampling_rate * 4;
        double[,] data = board_shim.get_current_board_data(n_samples);

        if (data.GetLength(1) < n_samples) return; // データが溜まるまで待機

        // 特定のチャンネル（EEG 1や2）のデータを抽出
        int channel = eeg_channels[targetChannelIndex];
        double[] raw_data = data.GetRow(channel);

        // --- 信号処理 ---
        // --- 信号処理 ---
        int start_index = 0;
        int end_index = raw_data.Length - 1;

        // 第5引数に直接数値を入れます
        // 2 = ALPHA, 3 = BETA です
        try 
        {
            // アルファ波フィルター (8.0 - 13.0 Hz)
            DataFilter.perform_bandpass_filter(raw_data, sampling_rate, 10.5, 2.5, 2, (int)FilterTypes.BUTTERWORTH, 4, 0);
            double alpha_power = DataFilter.get_band_power(raw_data, sampling_rate, 2);
            
            // ベータ波フィルター (13.0 - 30.0 Hz)
            DataFilter.perform_bandpass_filter(raw_data, sampling_rate, 21.5, 8.5, 2, (int)FilterTypes.BUTTERWORTH, 4, 0);
            double beta_power = DataFilter.get_band_power(raw_data, sampling_rate, 3);

            // --- UIの更新 ---
            UpdateUI(alpha_power, beta_power);
        }
        catch (BrainFlowError e)
        {
            // データが不足している場合などにエラーが出ることがあります
            Debug.LogWarning("Band power calculation failed: " + e.Message);
        }
    }

    void UpdateUI(double alpha, double beta)
    {
        // 小数点第2位まで表示
        if (alphaValueText != null) alphaValueText.text = $"Alpha: {alpha:F2}";
        if (betaValueText != null) betaValueText.text = $"Beta: {beta:F2}";

        // スライダー（最大値を100などに設定して動きを見る）
        if (alphaSlider != null) alphaSlider.value = (float)alpha;
    }

    private void OnDestroy()
    {
        if (board_shim != null) board_shim.release_session();
    }
}