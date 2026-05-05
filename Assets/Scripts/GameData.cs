using System.Collections.Generic;

/// <summary>
/// スプレッドシートの1行分のデータを表すシリアライズ可能なクラス。
/// スプレッドシートの列名とフィールド名を一致させてください。
/// </summary>
[System.Serializable]
public class GameData
{
    public int id;
    public string name;
    public int value;
}

/// <summary>
/// GASからのJSONレスポンス全体をラップするためのクラス。
/// ルートオブジェクトのキー "items" にデータ配列が格納されることを想定。
/// </summary>
[System.Serializable]
public class GameDataList
{
    public List<GameData> items;
}