using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// データ管理クラス
/// ローカルCSVが存在する場合はそれを優先して読み込み、
/// 存在しない場合はGAS経由でGoogleスプレッドシートからJSONデータを取得します。
/// </summary>
public class DataManager : MonoBehaviour
{
    [Header("Google Apps Script URL")]
    [SerializeField, Tooltip("GASのウェブアプリURLを指定")]
    private string gasUrl = "YOUR_GAS_URL_HERE";

    [Header("ローカルCSV設定")]
    [SerializeField, Tooltip("ローカルCSVファイル名（persistentDataPath配下）")]
    private string csvFileName = "data.csv";

    // ローカルCSVのフルパス
    private string LocalPath => Path.Combine(Application.persistentDataPath, csvFileName);

    private void Start()
    {
        LoadData();
    }

    /// <summary>
    /// データ読み込みのエントリポイント
    /// ローカルCSVが存在すればローカル読み込み、なければGASから取得します。
    /// </summary>
    public void LoadData()
    {
        if (File.Exists(LocalPath))
        {
            LoadFromLocal();
        }
        else
        {
            Debug.Log($"[DataManager] ローカルCSVが見つかりません。GASからデータを取得します。");
            StartCoroutine(LoadFromGAS());
        }
    }

    /// <summary>
    /// ローカルCSVファイルを読み込み、パース結果をログ出力します。
    /// </summary>
    private void LoadFromLocal()
    {
        Debug.Log($"[DataManager] ローカルCSVを読み込み開始: {LocalPath}");

        try
        {
            string[] lines = File.ReadAllLines(LocalPath);

            if (lines.Length == 0)
            {
                Debug.LogWarning("[DataManager] CSVファイルが空です。");
                return;
            }

            // 1行目をヘッダーとして取得
            string[] headers = lines[0].Split(',');

            // 2行目以降をデータ行としてパース
            List<Dictionary<string, string>> records = new List<Dictionary<string, string>>();

            for (int i = 1; i < lines.Length; i++)
            {
                string[] values = lines[i].Split(',');

                if (values.Length != headers.Length)
                {
                    Debug.LogWarning($"[DataManager] {i + 1}行目のカラム数がヘッダーと一致しません。スキップします。");
                    continue;
                }

                Dictionary<string, string> record = new Dictionary<string, string>();
                for (int j = 0; j < headers.Length; j++)
                {
                    record[headers[j]] = values[j];
                }
                records.Add(record);
            }

            // 読み込んだ内容をログ出力
            Debug.Log($"[DataManager] ローカルCSV読み込み完了。{records.Count}件のレコードを取得しました。");
            foreach (var record in records)
            {
                string log = string.Join(", ", record);
                Debug.Log($"[DataManager] Record: {log}");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[DataManager] ローカルCSV読み込み中にエラーが発生しました: {ex.Message}");
        }
    }

    /// <summary>
    /// GAS（Google Apps Script）のウェブアプリからJSONデータを取得し、ログ出力します。
    /// </summary>
    private IEnumerator LoadFromGAS()
    {
        Debug.Log($"[DataManager] GASへのリクエスト開始: {gasUrl}");

        using (UnityWebRequest request = UnityWebRequest.Get(gasUrl))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text;
                Debug.Log($"[DataManager] GASからの応答取得成功。JSON文字列:\n{json}");

                // GameDataListとしてパース
                GameDataList dataList = JsonUtility.FromJson<GameDataList>(json);

                if (dataList != null && dataList.items != null)
                {
                    Debug.Log($"[DataManager] GASデータ同期完了。{dataList.items.Count}件のレコードを取得しました。");

                    foreach (var item in dataList.items)
                    {
                        Debug.Log($"[DataManager] Record -> id: {item.id}, name: {item.name}, value: {item.value}");
                    }
                }
                else
                {
                    Debug.LogWarning("[DataManager] JSONパース結果がnull、またはitemsが存在しません。");
                }
            }
            else
            {
                Debug.LogError($"[DataManager] GASリクエスト失敗: {request.error}");
            }
        }
    }
}