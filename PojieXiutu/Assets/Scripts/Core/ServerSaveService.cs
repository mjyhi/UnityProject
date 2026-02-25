using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public sealed class ServerSaveService : MonoBehaviour
{
    [SerializeField] private string saveEndpoint = "";
    [SerializeField] private string saveId = "local";
    [SerializeField] private bool uploadOnSave = false;
    [SerializeField] private bool autoSyncOnStart = false;
    [SerializeField] private string collectEndpoint = "";

    private bool _isUploading;
    private bool _isDownloading;
    private bool _isCollecting;
    private bool _deferAutoSync;
    private string _queuedUploadJson;

    public bool UploadOnSave => uploadOnSave;
    public bool AutoSyncOnStart => autoSyncOnStart;
    public bool HasCollectEndpoint => !string.IsNullOrWhiteSpace(GetCollectEndpoint());
    public bool DeferAutoSync
    {
        get => _deferAutoSync;
        set => _deferAutoSync = value;
    }

    public event Action<SaveData, long> OnSaveSynced;
    public event Action OnSaveMissing;
    public event Action OnUploadSucceeded;

    private void Start()
    {
        if (autoSyncOnStart && !_deferAutoSync)
        {
            BeginSync();
        }
    }

    public void BeginSync()
    {
        if (_isDownloading)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(saveEndpoint) || string.IsNullOrWhiteSpace(saveId))
        {
            Debug.LogWarning("ServerSaveService: saveEndpoint/saveId 为空，无法同步存档。");
            return;
        }

        var url = saveEndpoint.TrimEnd('/') + "/" + saveId;
        StartCoroutine(DownloadRoutine(url));
    }

    public void Collect()
    {
        if (_isCollecting)
        {
            return;
        }

        var endpoint = GetCollectEndpoint();
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(saveId))
        {
            Debug.LogWarning("ServerSaveService: collectEndpoint/saveId 为空，无法出关结算。");
            return;
        }

        var url = endpoint.TrimEnd('/') + "/" + saveId;
        StartCoroutine(CollectRoutine(url));
    }

    public void Upload(SaveData data)
    {
        if (data == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(saveEndpoint) || string.IsNullOrWhiteSpace(saveId))
        {
            return;
        }

        var url = saveEndpoint.TrimEnd('/') + "/" + saveId;
        var json = JsonUtility.ToJson(data);
        if (_isUploading)
        {
            _queuedUploadJson = json;
            return;
        }

        StartCoroutine(UploadRoutine(url, json));
    }

    private IEnumerator UploadRoutine(string url, string json)
    {
        _isUploading = true;

        var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        var bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        var success = request.result == UnityWebRequest.Result.Success;
        if (!success)
        {
            Debug.LogWarning($"ServerSaveService: 上传失败 {request.error}");
        }

        _isUploading = false;

        if (!string.IsNullOrWhiteSpace(_queuedUploadJson))
        {
            var queued = _queuedUploadJson;
            _queuedUploadJson = null;
            StartCoroutine(UploadRoutine(url, queued));
            yield break;
        }

        if (success)
        {
            OnUploadSucceeded?.Invoke();
        }
    }

    private IEnumerator DownloadRoutine(string url)
    {
        _isDownloading = true;

        using (var request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                if (request.result == UnityWebRequest.Result.ProtocolError && request.responseCode == 404)
                {
                    OnSaveMissing?.Invoke();
                    _isDownloading = false;
                    yield break;
                }

                Debug.LogWarning($"ServerSaveService: 下载失败 {request.error}");
                _isDownloading = false;
                yield break;
            }

            if (!TryHandleSaveResponse(request.downloadHandler.text))
            {
                _isDownloading = false;
                yield break;
            }
        }

        _isDownloading = false;
    }

    private IEnumerator CollectRoutine(string url)
    {
        _isCollecting = true;
        using (var request = UnityWebRequest.PostWwwForm(url, ""))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"ServerSaveService: 出关失败 {request.error}");
                _isCollecting = false;
                yield break;
            }

            TryHandleSaveResponse(request.downloadHandler.text);
        }

        _isCollecting = false;
    }

    private bool TryHandleSaveResponse(string json)
    {
        var response = JsonUtility.FromJson<ServerSaveResponse>(json);
        if (response == null || response.Payload == null)
        {
            Debug.LogWarning("ServerSaveService: 返回内容无效。");
            return false;
        }

        if (response.Payload.idle == null)
        {
            response.Payload.idle = new IdleData();
        }

        response.Payload.idle.retreatSeconds = response.PendingSeconds;
        response.Payload.idle.lastUtcTicks = response.ServerUtcUnixSeconds * System.TimeSpan.TicksPerSecond;

        OnSaveSynced?.Invoke(response.Payload, response.ServerUtcUnixSeconds);
        return true;
    }

    private string GetCollectEndpoint()
    {
        if (!string.IsNullOrWhiteSpace(collectEndpoint))
        {
            return collectEndpoint;
        }

        if (string.IsNullOrWhiteSpace(saveEndpoint))
        {
            return string.Empty;
        }

        if (saveEndpoint.EndsWith("/save", StringComparison.OrdinalIgnoreCase))
        {
            return saveEndpoint.Substring(0, saveEndpoint.Length - 4) + "collect";
        }

        return saveEndpoint.TrimEnd('/') + "/collect";
    }

    [Serializable]
    private sealed class ServerSaveResponse
    {
        public string SaveId = "";
        public long ServerUtcUnixSeconds;
        public SaveData Payload;
        public long PendingSeconds;
    }
}
