# Unity GAS Data Sync System

Unity起動時にGoogleスプレッドシートから最新データを自動取得し、ローカルファイル（CSV）が存在する場合はそれを優先して読み込むデータ管理システム。

## 1. 要件定義 (Requirements)

- **コスト**: 完全無料で構築すること。
- **データ同期**: ゲーム起動時にGAS（Google Apps Script）経由で最新のスプレッドシート情報を取得すること。
- **ローカル優先の実装**: `Application.persistentDataPath`（または指定パス）にCSVファイルが存在する場合、ネットワーク通信を行わずにローカルデータを優先してロードすること。

## 2. システム構成 (Architecture)

1.  **Data Source**: Google Spreadsheets
2.  **API Layer**: Google Apps Script (Web App / JSON API)
3.  **Client**: Unity (UnityWebRequest)
4.  **Local Storage**: `data.csv` (手動配置またはバックアップ用)

## 3. セットアップ手順

### Step 1: Google Apps Script (GAS) の設定

1.  スプレッドシートの「拡張機能」>「Apps Script」を開く。
2.  以下のコードを実装し、ウェブアプリとしてデプロイする。
    - 種類：ウェブアプリ
    - アクセスできるユーザー：全員
3.  発行された **ウェブアプリURL** を控えておく。

```javascript
function doGet(e) {
  const sheet = SpreadsheetApp.getActiveSpreadsheet().getActiveSheet();
  const data = sheet.getDataRange().getValues();
  const headers = data[0];
  const result = [];

  for (let i = 1; i < data.length; i++) {
    let obj = {};
    for (let j = 0; j < headers.length; j++) {
      obj[headers[j]] = data[i][j];
    }
    result.push(obj);
  }

  const output = { "items": result };
  return ContentService.createTextOutput(JSON.stringify(output))
    .setMimeType(ContentService.MimeType.JSON);
}
```

### Step 2: Unity側の実装

#### データ構造の定義
スプレッドシートの列名と一致するシリアライズ可能なクラスを作成します。

```csharp
[System.Serializable]
public class GameData
{
    public int id;
    public string name;
    public int value;
}

[System.Serializable]
public class GameDataList
{
    public List<GameData> items;
}
```

#### データロードロジック
`DataManager.cs` を作成し、以下の優先順位で読み込みを実装します。

1.  `Application.persistentDataPath/data.csv` の存在確認。
2.  存在すれば CSV をパース。
3.  存在しなければ GAS 経由で JSON を取得。

```csharp
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public class DataManager : MonoBehaviour
{
    [SerializeField] private string gasUrl = "YOUR_GAS_URL";
    private string LocalPath => Path.Combine(Application.persistentDataPath, "data.csv");

    private void Start()
    {
        LoadData();
    }

    public void LoadData()
    {
        if (File.Exists(LocalPath))
        {
            LoadFromLocal();
        }
        else
        {
            StartCoroutine(LoadFromGAS());
        }
    }

    private void LoadFromLocal()
    {
        // CSV読み込みロジック (StreamReader等)
        Debug.Log($"Local file loaded from: {LocalPath}");
    }

    private IEnumerator LoadFromGAS()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(gasUrl))
        {
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                var json = request.downloadHandler.text;
                var data = JsonUtility.FromJson<GameDataList>(json);
                Debug.Log("GAS Data synchronized.");
            }
        }
    }
}
```

## 4. 運用・注意点

- **GASのデプロイ**: コードを修正した際は、必ず「新しいデプロイ」としてバージョンを更新すること。
- **JSONパース**: `JsonUtility` を使用するため、レスポンスのルートは必ずオブジェクト（`items` 等のキーを持つ）である必要があります。

---