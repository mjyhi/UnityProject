# 破界修途：万界飞升 · 数据库设计（MySQL）

本文档用于描述当前版本的数据库结构与扩展方向，便于后端实现与存档迁移对齐。

## 1. 设计目标

- 覆盖玩家粗略信息、登录离线统计、当前大陆状态、技能系统与吐纳离线收益
- 兼容现有 `SaveManager` 的版本迁移思路（`save_version`）
- 为异火/门派/头衔/传承与 Insight/Legacy 等系统预留扩展表

## 2. 约定与规范

- 数据库：MySQL 8.0，存储引擎 InnoDB
- 字符集：`utf8mb4`，排序规则 `utf8mb4_0900_ai_ci`
- 时间：全部使用 UTC，精度 `DATETIME(3)`
- 资源数值：`BIGINT UNSIGNED`
- 玩家名长度：最长 6 个中文字符（`player.name` 使用 `VARCHAR(6)`）
- 吐纳计时允许小数，使用 `DECIMAL(6,3)` 存储秒数
- 离线收益上限为全局配置项（不存入 `player_idle_state`）
- 离线池资源使用 `INT UNSIGNED`（与钱包区分，避免过度占用）
- 关键写入：资源结算、突破/破界、技能升级建议事务包裹

## 3. 核心实体关系（摘要）

- `player`：玩家基本信息与当前大陆指针
- `player_login_session`：登录/下线记录（在线时长可由登录/登出时间计算）
- `player_wallet`：可用资源钱包
- `player_idle_state`：吐纳周期与离线池
- `player_realm_state`：玩家在各大陆的状态
- `player_skill`：所有系统技能等级（武学/斗技/异火/门派/头衔/传承）
- `player_unlock`：系统解锁状态（已解锁但无技能等级的情况）
- `player_legacy`：永久加成与 Insight/Legacy 明细

## 4. 核心表结构（DDL）

```sql
CREATE TABLE player (
  player_id        BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  account_id       BIGINT UNSIGNED NULL,
  name             VARCHAR(6) NOT NULL,
  create_at        DATETIME(3) NOT NULL,
  last_login_at    DATETIME(3) NULL,
  last_logout_at   DATETIME(3) NULL,
  current_realm_id INT UNSIGNED NOT NULL DEFAULT 1,
  save_version     INT UNSIGNED NOT NULL DEFAULT 0,
  status           TINYINT UNSIGNED NOT NULL DEFAULT 0,
  updated_at       DATETIME(3) NOT NULL,
  PRIMARY KEY (player_id),
  KEY idx_player_account (account_id),
  KEY idx_player_last_login (last_login_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_login_session (
  session_id     BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  player_id      BIGINT UNSIGNED NOT NULL,
  login_at       DATETIME(3) NOT NULL,
  logout_at      DATETIME(3) NULL,
  device_id      VARCHAR(64) NULL,
  client_version VARCHAR(32) NULL,
  extra_json     JSON NULL,
  PRIMARY KEY (session_id),
  KEY idx_session_player_time (player_id, login_at),
  KEY idx_session_login_at (login_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_wallet (
  player_id  BIGINT UNSIGNED NOT NULL,
  qi         BIGINT UNSIGNED NOT NULL DEFAULT 0,
  gold       BIGINT UNSIGNED NOT NULL DEFAULT 0,
  power      BIGINT UNSIGNED NOT NULL DEFAULT 0,
  extra_json JSON NULL,
  updated_at DATETIME(3) NOT NULL,
  PRIMARY KEY (player_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_idle_state (
  player_id               BIGINT UNSIGNED NOT NULL,
  breath_cycle_seconds    DECIMAL(6,3) NOT NULL DEFAULT 5.000,
  breath_progress_seconds DECIMAL(6,3) NOT NULL DEFAULT 0.000,
  breath_stored_seconds   INT UNSIGNED NOT NULL DEFAULT 0,
  stored_qi               INT UNSIGNED NOT NULL DEFAULT 0,
  stored_gold             INT UNSIGNED NOT NULL DEFAULT 0,
  stored_power            INT UNSIGNED NOT NULL DEFAULT 0,
  last_tick_at            DATETIME(3) NULL,
  last_collect_at         DATETIME(3) NULL,
  save_version            INT UNSIGNED NOT NULL DEFAULT 0,
  updated_at              DATETIME(3) NOT NULL,
  PRIMARY KEY (player_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_realm_state (
  player_id     BIGINT UNSIGNED NOT NULL,
  realm_id      INT UNSIGNED NOT NULL,
  stage_index   INT UNSIGNED NOT NULL,
  sublevel      INT UNSIGNED NOT NULL,
  break_count   INT UNSIGNED NOT NULL DEFAULT 0,
  realm_power   BIGINT UNSIGNED NOT NULL DEFAULT 0,
  last_enter_at DATETIME(3) NULL,
  last_exit_at  DATETIME(3) NULL,
  feature_json  JSON NULL,
  updated_at    DATETIME(3) NOT NULL,
  PRIMARY KEY (player_id, realm_id),
  KEY idx_realm (realm_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_skill (
  player_id   BIGINT UNSIGNED NOT NULL,
  system_type TINYINT UNSIGNED NOT NULL,
  skill_id    VARCHAR(64) NOT NULL,
  level       INT UNSIGNED NOT NULL DEFAULT 0,
  mastery     SMALLINT UNSIGNED NOT NULL DEFAULT 0,
  unlocked_at DATETIME(3) NULL,
  updated_at  DATETIME(3) NOT NULL,
  PRIMARY KEY (player_id, system_type, skill_id),
  CHECK (system_type IN (1,2,3,4,5,6,7))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_unlock (
  player_id   BIGINT UNSIGNED NOT NULL,
  unlock_type TINYINT UNSIGNED NOT NULL,
  unlock_id   VARCHAR(64) NOT NULL,
  unlocked_at DATETIME(3) NOT NULL,
  PRIMARY KEY (player_id, unlock_type, unlock_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_legacy (
  player_id  BIGINT UNSIGNED NOT NULL,
  legacy_id  VARCHAR(64) NOT NULL,
  level      INT UNSIGNED NOT NULL DEFAULT 0,
  value      DECIMAL(18,6) NOT NULL DEFAULT 0,
  updated_at DATETIME(3) NOT NULL,
  PRIMARY KEY (player_id, legacy_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
```

## 5. 可选扩展表（按需启用）

```sql
CREATE TABLE account (
  account_id   BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  provider     VARCHAR(32) NOT NULL,
  provider_uid VARCHAR(128) NOT NULL,
  create_at    DATETIME(3) NOT NULL,
  status       TINYINT UNSIGNED NOT NULL DEFAULT 0,
  PRIMARY KEY (account_id),
  UNIQUE KEY uk_provider_uid (provider, provider_uid)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE player_device (
  device_id    VARCHAR(64) NOT NULL,
  player_id    BIGINT UNSIGNED NOT NULL,
  os           VARCHAR(32) NULL,
  model        VARCHAR(64) NULL,
  last_seen_at DATETIME(3) NOT NULL,
  PRIMARY KEY (device_id),
  KEY idx_device_player (player_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE dim_realm (
  realm_id       INT UNSIGNED NOT NULL,
  name           VARCHAR(64) NOT NULL,
  order_idx      INT UNSIGNED NOT NULL,
  config_version INT UNSIGNED NOT NULL,
  PRIMARY KEY (realm_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
```

## 6. 字段映射与说明（摘要）

- `player.save_version`：对应当前存档版本（现有 SaveManager 逻辑）
- `player.current_realm_id`：当前所在大陆（具体境界存于 `player_realm_state`）
- `player_idle_state.breath_*`：对应吐纳周期、储能池与离线收益
- `player_idle_state.save_version`：区分吐纳数据是否来自旧版本
- `player_realm_state.stage_index/sublevel`：当前境界/层级
- `player_skill.system_type`：区分武学/斗技/异火/门派/头衔/传承等系统
- `player_unlock`：用于“系统已解锁但暂无技能等级”的状态
- `player_legacy`：永久加成与 Insight/Legacy 明细（如 `legacy_qi_pct/legacy_gold_pct/legacy_power_pct`）
- `player_realm_state.feature_json`：大陆内细节（斗技/竞技/副本等）快速扩展

## 7. 建议的 system_type 枚举（占位）

- 1: martial
- 2: battle_art
- 3: flame
- 4: sect
- 5: title
- 6: legacy
- 7: inheritance

## 8. 关键事务场景（建议）

- 收菜/结算：`player_idle_state` + `player_wallet` 同事务更新
- 技能升级：`player_skill` + `player_wallet` 同事务更新
- 突破/破界：`player_realm_state` + `player_wallet` + `player_idle_state` 同事务更新

## 9. 待确认项

- 是否启用账号体系与多角色（决定 `account` 表是否落地）
- `feature_json` 中拟存储的大陆细节（是否需要拆分结构化表）
- `system_type` / `unlock_type` / `legacy_id` 的枚举范围与命名规范
