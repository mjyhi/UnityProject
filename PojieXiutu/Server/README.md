# PJXT Server (ASP.NET Core)

## Endpoints

- `GET /api/health`
  - Returns `{ "status": "ok" }`

- `GET /api/time`
  - Returns `{ "utcUnixSeconds": 1710000000 }`

- `POST /api/save/{saveId}`
  - Body: Unity SaveData JSON
  - Response: `{ "SaveId": "local", "ServerUtcUnixSeconds": 1710000000, "PendingSeconds": 300, "Payload": { ... } }`

- `GET /api/save/{saveId}`
  - Response: same as POST

- `POST /api/collect/{saveId}`
  - Response: same as POST (结算后更新 payload)

## Run

```bash
dotnet run --project PojieXiutu/Server
```

## Unity配置

- `ServerTimeService.timeEndpoint`: `http://localhost:5000/api/time`
- `ServerSaveService.saveEndpoint`: `http://localhost:5000/api/save`
- `ServerSaveService.collectEndpoint`: 留空会自动使用 `/api/collect`
- 启动同步: `ServerSaveService.autoSyncOnStart = true`
- 未找到存档时会自动上传本地存档
