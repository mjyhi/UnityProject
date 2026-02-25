using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public sealed class ServerTimeService : MonoBehaviour
{
    [SerializeField] private string timeEndpoint = "";
    [SerializeField] private bool autoSyncOnStart = false;
    [SerializeField] private float syncIntervalSeconds = 5f;

    private bool _isSyncing;
    private long _lastUtcTicks;
    private float _syncTimer;
    private float _lastSyncRealtime;
    private string _lastError = "";

    public event Action<long> OnTimeSynced;

    public bool HasTime => _lastUtcTicks > 0;
    public long LastUtcTicks => _lastUtcTicks;
    public string LastError => _lastError;
    public bool HasEndpoint => !string.IsNullOrWhiteSpace(timeEndpoint);
    public bool IsSyncing => _isSyncing;
    public float SyncIntervalSeconds => syncIntervalSeconds;
    public float LastSyncAge => _lastSyncRealtime <= 0f ? -1f : Time.unscaledTime - _lastSyncRealtime;

    private void Start()
    {
        if (autoSyncOnStart)
        {
            BeginSync();
        }
    }

    private void Update()
    {
        if (!autoSyncOnStart || syncIntervalSeconds <= 0f)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(timeEndpoint))
        {
            return;
        }

        if (_isSyncing)
        {
            return;
        }

        _syncTimer += Time.unscaledDeltaTime;
        if (_syncTimer >= syncIntervalSeconds)
        {
            _syncTimer = 0f;
            BeginSync();
        }
    }

    public void BeginSync()
    {
        if (_isSyncing)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(timeEndpoint))
        {
            Debug.LogWarning("ServerTimeService: timeEndpoint 为空，离线累计将不会生效。");
            _lastError = "timeEndpoint 为空";
            return;
        }

        StartCoroutine(SyncRoutine());
    }

    public long GetEstimatedUtcTicks()
    {
        if (_lastUtcTicks <= 0)
        {
            return 0;
        }

        var deltaSeconds = Time.unscaledTime - _lastSyncRealtime;
        return _lastUtcTicks + (long)(deltaSeconds * TimeSpan.TicksPerSecond);
    }

    private IEnumerator SyncRoutine()
    {
        _isSyncing = true;
        using (var request = UnityWebRequest.Get(timeEndpoint))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"ServerTimeService: 同步失败 {request.error}");
                _lastError = request.error;
                _isSyncing = false;
                yield break;
            }

            if (TryParseTicks(request.downloadHandler.text, out var ticks))
            {
                _lastUtcTicks = ticks;
                _lastSyncRealtime = Time.unscaledTime;
                _lastError = "";
                OnTimeSynced?.Invoke(_lastUtcTicks);
            }
            else
            {
                Debug.LogWarning("ServerTimeService: 时间解析失败，请检查接口返回格式。");
                _lastError = "时间解析失败";
            }
        }

        _isSyncing = false;
    }

    private static bool TryParseTicks(string json, out long ticks)
    {
        ticks = 0;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        var payload = JsonUtility.FromJson<ServerTimeResponse>(json);
        if (payload == null)
        {
            return false;
        }

        if (payload.utcTicks > 0)
        {
            ticks = payload.utcTicks;
            return true;
        }

            if (payload.utcUnixMilliseconds > 0)
            {
                ticks = payload.utcUnixMilliseconds * TimeSpan.TicksPerMillisecond;
                return true;
            }

            if (payload.utcUnixSeconds > 0)
            {
                ticks = payload.utcUnixSeconds * TimeSpan.TicksPerSecond;
                return true;
            }

            if (payload.utcUnix > 0)
            {
                ticks = payload.utcUnix * TimeSpan.TicksPerSecond;
                return true;
            }

            if (payload.unixtime > 0)
            {
                ticks = payload.unixtime * TimeSpan.TicksPerSecond;
                return true;
            }

            return false;
        }

        [Serializable]
        private sealed class ServerTimeResponse
        {
            public long utcTicks;
            public long utcUnixSeconds;
            public long utcUnixMilliseconds;
            public long utcUnix;
            public long unixtime;
        }
}
