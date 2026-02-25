using UnityEngine;

public sealed class GameRoot : MonoBehaviour
{
    private const float AutoSaveInterval = 10f;

    private SaveManager _saveManager;
    private Wallet _wallet;
    private ProgressionManager _progression;
    private IdleManager _idle;
    private MartialSystem _martial;
    private GongfaSystem _gongfa;
    private ServerTimeService _timeService;
    private ServerSaveService _saveService;

    private float _saveTimer;
    private bool _pendingAutoSync;

    public SaveManager SaveManager => _saveManager;
    public Wallet Wallet => _wallet;
    public ProgressionManager Progression => _progression;
    public IdleManager Idle => _idle;
    public MartialSystem Martial => _martial;
    public GongfaSystem Gongfa => _gongfa;
    public ServerTimeService TimeService => _timeService;
    public ServerSaveService SaveService => _saveService;

    private void Awake()
    {
        _saveManager = GetOrAdd<SaveManager>();
        _wallet = GetOrAdd<Wallet>();
        _progression = GetOrAdd<ProgressionManager>();
        _idle = GetOrAdd<IdleManager>();
        _martial = GetOrAdd<MartialSystem>();
        _gongfa = GetOrAdd<GongfaSystem>();
        _timeService = GetOrAdd<ServerTimeService>();
        _saveService = GetOrAdd<ServerSaveService>();
        if (_saveService != null)
        {
            _saveService.DeferAutoSync = true;
        }

        _saveManager.Load();
        ApplySave(_saveManager.Data);

        var useServerTimeForRetreat = true;
        _idle.Init(_wallet, _progression, _timeService, _gongfa, useServerTimeForRetreat);
        _saveService.OnSaveSynced += HandleServerSaveSynced;
        _saveService.OnSaveMissing += HandleServerSaveMissing;
        _saveService.OnUploadSucceeded += HandleUploadSucceeded;
        _timeService.BeginSync();
        BeginAutoSyncIfNeeded();
    }

    private void Update()
    {
        _saveTimer += Time.unscaledDeltaTime;
        if (_saveTimer >= AutoSaveInterval)
        {
            _saveTimer = 0f;
            Save();
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            Save();
        }
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    private void HandleServerSaveSynced(SaveData data, long serverUtcUnixSeconds)
    {
        if (_saveManager.Data != null && _saveManager.Data.dirty)
        {
            return;
        }

        ApplySave(data);
        _saveManager.Save(data);
    }

    private void HandleServerSaveMissing()
    {
        if (_saveService == null)
        {
            return;
        }

        _saveService.Upload(BuildSaveData(false));
    }

    public void Save(bool forceUpload = false, bool markDirty = false)
    {
        var currentDirty = _saveManager.Data != null && _saveManager.Data.dirty;
        var data = BuildSaveData(markDirty || currentDirty);
        _saveManager.Save(data);
        if (_saveService != null && (_saveService.UploadOnSave || forceUpload))
        {
            _saveService.Upload(BuildSaveData(false));
        }
    }

    public void Collect()
    {
        if (_saveService != null && _saveService.HasCollectEndpoint)
        {
            _saveService.Collect();
            return;
        }

        _idle.Collect();
        Save(false, true);
    }

    public void TryBreakthrough()
    {
        if (_progression.TryBreakthrough(_wallet))
        {
            Save(true, true);
        }
    }

    public void TryUpgradeMartial()
    {
        if (_martial.TryUpgrade(_wallet))
        {
            Save(true, true);
        }
    }

    public void TryUpgradeGongfa(int index)
    {
        if (_gongfa.TryUpgrade(index, _wallet, _progression))
        {
            Save(true, true);
        }
    }

    private void ApplySave(SaveData data)
    {
        if (data == null)
        {
            return;
        }

        _wallet.SetFromData(data.wallet);
        _progression.SetFromData(data.progression);
        _idle.SetFromData(data.idle);
        _martial.SetFromData(data.martial);
        _gongfa.SetFromData(data.gongfa);
    }

    private SaveData BuildSaveData(bool dirty)
    {
        return new SaveData
        {
            version = SaveManager.CurrentVersion,
            dirty = dirty,
            wallet = _wallet.ToData(),
            progression = _progression.ToData(),
            idle = _idle.ToData(),
            martial = _martial.ToData(),
            gongfa = _gongfa.ToData(),
        };
    }

    private void BeginAutoSyncIfNeeded()
    {
        if (_saveService == null || !_saveService.AutoSyncOnStart)
        {
            return;
        }

        if (_saveManager.Data != null && _saveManager.Data.dirty)
        {
            _pendingAutoSync = true;
            _saveService.Upload(BuildSaveData(false));
        }
        else
        {
            _saveService.BeginSync();
        }
    }

    private void HandleUploadSucceeded()
    {
        if (_saveManager.Data != null && _saveManager.Data.dirty)
        {
            _saveManager.Save(BuildSaveData(false));
        }

        if (_pendingAutoSync)
        {
            _pendingAutoSync = false;
            _saveService?.BeginSync();
        }
    }

    private T GetOrAdd<T>() where T : Component
    {
        var existing = GetComponent<T>();
        return existing != null ? existing : gameObject.AddComponent<T>();
    }
}
