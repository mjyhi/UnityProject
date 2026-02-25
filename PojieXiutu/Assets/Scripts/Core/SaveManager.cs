using System.IO;
using UnityEngine;

public sealed class SaveManager : MonoBehaviour
{
    public const int CurrentVersion = 1;

    private SaveData _data;
    private string _savePath;

    public SaveData Data => _data;

    private void Awake()
    {
        _savePath = Path.Combine(Application.persistentDataPath, "pjxt_save.json");
    }

    public void Load()
    {
        if (File.Exists(_savePath))
        {
            var json = File.ReadAllText(_savePath);
            _data = JsonUtility.FromJson<SaveData>(json);
        }

        if (_data == null)
        {
            _data = new SaveData();
        }

        ApplyMigrations(_data);
    }

    public void Save(SaveData data)
    {
        if (data == null)
        {
            return;
        }

        data.version = CurrentVersion;
        _data = data;
        var json = JsonUtility.ToJson(data, true);
        File.WriteAllText(_savePath, json);
    }

    private static void ApplyMigrations(SaveData data)
    {
        if (data.wallet == null)
        {
            data.wallet = new WalletData();
        }

        if (data.progression == null)
        {
            data.progression = new ProgressionData();
        }

        if (data.idle == null)
        {
            data.idle = new IdleData();
        }

        if (data.martial == null)
        {
            data.martial = new MartialData();
        }

        if (data.gongfa == null)
        {
            data.gongfa = new GongfaData();
        }

        if (data.gongfa.levels == null || data.gongfa.levels.Length != GongfaCatalog.Count)
        {
            data.gongfa.levels = new int[GongfaCatalog.Count];
        }

        data.version = CurrentVersion;
    }
}
