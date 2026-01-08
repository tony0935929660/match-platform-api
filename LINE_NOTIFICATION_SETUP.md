# LINE 官方帳號提醒功能 - 實作說明

## ✅ 已完成項目

### 1. 安裝套件
已在 `MatchPlatformApi.csproj` 中新增 Hangfire 相關套件：
- Hangfire.Core (v1.8.17)
- Hangfire.SqlServer (v1.8.17)
- Hangfire.AspNetCore (v1.8.17)

### 2. 建立服務檔案

#### LINE 通知服務
- **`Services/ILineNotificationService.cs`** - 介面定義
- **`Services/LineNotificationService.cs`** - 實作
  - 發送文字訊息
  - 發送 Flex Message（美觀的卡片式訊息）
  - 批次發送功能
  - 自動處理 API rate limiting

#### 比賽提醒服務
- **`Services/IMatchNotificationService.cs`** - 介面定義
- **`Services/MatchNotificationService.cs`** - 實作
  - 查詢即將開始的比賽（開賽前 1-1.5 小時）
  - 發送提醒給所有參與者
  - 使用台灣時區
  - 優先使用 Flex Message，失敗則降級為文字訊息

### 3. 設定 Hangfire
已在 `Program.cs` 中完成：
- 註冊 Hangfire 服務
- 使用 SQL Server 儲存任務
- 啟用 Hangfire Dashboard（可透過 `/hangfire` 訪問）
- 設定定時任務：每 30 分鐘執行一次

### 4. 更新配置檔
已在 `appsettings.json` 和 `appsettings.Production.json` 中新增 LINE Messaging 設定

---

## 📋 後續設定步驟

### 步驟 1：取得 LINE Channel Access Token

1. 前往 [LINE Developers Console](https://developers.line.biz/console/)
2. 選擇你的 Messaging API Channel
3. 在 **「Messaging API」** 頁籤中找到 **「Channel access token」**
4. 如果還沒有，點擊 **「Issue」** 按鈕產生
5. 複製 token

### 步驟 2：設定 Channel Access Token

#### 本地開發環境
編輯 `appsettings.json` 或 `appsettings.Development.json`：
```json
{
  "LineMessaging": {
    "ChannelAccessToken": "你的 Channel Access Token"
  }
}
```

#### Azure 生產環境
**建議使用 Azure App Service 的應用程式設定（更安全）：**

1. 進入 Azure Portal
2. 找到你的 App Service 或 Container App
3. 進入 **「設定」** > **「應用程式設定」**
4. 新增設定：
   - 名稱：`LineMessaging:ChannelAccessToken`
   - 值：你的 Channel Access Token
   - 勾選「部署位置設定」（如果有多個環境）

或編輯 `appsettings.Production.json`（但要注意不要 commit 到 Git）

### 步驟 3：執行資料庫遷移

Hangfire 需要在資料庫中建立表格來儲存任務：

```bash
# 本地開發
dotnet ef migrations add AddHangfireTables
dotnet ef database update

# 或者讓 Hangfire 自動建立表格（第一次執行時）
dotnet run
```

### 步驟 4：測試功能

#### 測試 LINE 推播
建議先手動測試發送功能：

```csharp
// 可以在 Controller 中新增測試端點
[HttpPost("test-notification")]
public async Task<IActionResult> TestNotification([FromBody] TestNotificationRequest request)
{
    var result = await _lineNotificationService.SendPushMessageAsync(
        request.LineUserId, 
        "這是一則測試訊息"
    );
    return Ok(new { success = result });
}
```

#### 查看 Hangfire Dashboard
1. 啟動應用程式
2. 訪問：`http://localhost:8080/hangfire`
3. 可以看到：
   - 定時任務列表
   - 任務執行歷史
   - 成功/失敗統計
   - 可手動觸發任務測試

---

## ⚙️ 功能說明

### 定時任務邏輯
- **執行頻率**：每 30 分鐘（可在 `Program.cs` 中修改 cron 表達式）
- **提醒時機**：查詢開賽時間在「現在 + 1 小時」到「現在 + 1.5 小時」之間的比賽
- **目標對象**：比賽的所有參與者（`Participant`）

### Cron 表達式說明
在 `Program.cs` 中：
```csharp
"*/30 * * * *"  // 每 30 分鐘
```

其他常用範例：
- `"0 * * * *"` - 每小時整點
- `"0 */2 * * *"` - 每 2 小時
- `"0 8 * * *"` - 每天早上 8 點
- `"0 8,20 * * *"` - 每天早上 8 點和晚上 8 點

### 訊息格式

#### 文字訊息
```
🏃‍♂️ 比賽提醒通知

📅 比賽名稱：週末籃球賽
🏀 運動類型：Basketball
📍 場地：台北體育館
🗺️  地址：台北市信義區...
⏰ 時間：2026/01/08 14:00 - 16:00
💰 費用：$300 / 人

請準時參加，期待與您相見！
```

#### Flex Message
美觀的卡片式訊息，包含：
- 藍色標題區塊
- 結構化的比賽資訊
- emoji 圖示
- 適合手機閱讀

---

## 🔒 安全性建議

### 1. Hangfire Dashboard 授權
**重要**：目前 Dashboard 允許所有人訪問，生產環境請修改：

```csharp
// 在 Program.cs 中
public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        // 方案 1：檢查 IP 白名單
        var remoteIp = context.GetHttpContext().Connection.RemoteIpAddress?.ToString();
        return remoteIp == "你的IP";
        
        // 方案 2：要求特定的 header
        var authHeader = context.GetHttpContext().Request.Headers["X-Admin-Key"];
        return authHeader == "你的密鑰";
        
        // 方案 3：整合現有的 JWT 驗證
        // ...
    }
}
```

### 2. Channel Access Token 保護
- ❌ 不要 commit 到 Git
- ✅ 使用 Azure App Service 應用程式設定
- ✅ 或使用 Azure Key Vault

---

## 📊 監控與除錯

### Hangfire Dashboard 功能
訪問 `/hangfire` 可以：
1. **查看任務狀態**：成功、失敗、進行中
2. **手動觸發任務**：測試時很有用
3. **查看錯誤日誌**：如果任務失敗會顯示詳細錯誤
4. **重新執行失敗的任務**
5. **查看任務執行歷史**

### 檢查日誌
服務中已加入完整的日誌：
```csharp
_logger.LogInformation("Found {Count} upcoming matches", upcomingMatches.Count);
_logger.LogWarning("Failed to send flex message, trying text message");
_logger.LogError(ex, "Error occurred while sending match reminder");
```

在 Azure 中可以透過：
- Application Insights
- Log Stream
- 診斷記錄

---

## 🎯 調整提醒時機

如果想修改提醒時機，編輯 `MatchNotificationService.cs`：

```csharp
// 目前：開賽前 1-1.5 小時
var reminderStartTime = nowInTaipei.AddHours(1);
var reminderEndTime = nowInTaipei.AddMinutes(90);

// 改為：開賽前 2-2.5 小時
var reminderStartTime = nowInTaipei.AddHours(2);
var reminderEndTime = nowInTaipei.AddMinutes(150);

// 改為：開賽前 30-60 分鐘
var reminderStartTime = nowInTaipei.AddMinutes(30);
var reminderEndTime = nowInTaipei.AddMinutes(60);
```

---

## 🚀 部署到 Azure

### 自動部署
當你 push 到 repository 時，Azure 會自動：
1. 拉取程式碼
2. 編譯並包含 Hangfire
3. 執行應用程式
4. Hangfire 會自動建立需要的資料庫表格
5. 定時任務會自動開始執行

### 確認部署成功
1. 訪問 `https://你的域名/hangfire`
2. 查看是否有 `send-upcoming-match-reminders` 任務
3. 等待 30 分鐘或手動觸發測試

---

## ❓ 常見問題

### Q1: Hangfire 表格在哪裡？
A: Hangfire 會在同一個資料庫中建立以 `HangFire.` 開頭的表格（約 13 個表格）

### Q2: 如何確認任務有在執行？
A: 訪問 `/hangfire`，在「Recurring jobs」頁籤可以看到執行歷史

### Q3: 任務失敗了怎麼辦？
A: 
1. 在 Hangfire Dashboard 中查看錯誤訊息
2. 檢查 Channel Access Token 是否正確
3. 檢查 User 的 LineId 是否正確
4. 查看應用程式日誌

### Q4: 可以立即測試嗎？
A: 可以！在 Hangfire Dashboard 中找到任務，點擊「Trigger now」手動執行

### Q5: 如何停用提醒功能？
A: 在 Hangfire Dashboard 中找到任務，點擊「Delete」刪除定時任務

---

## 📝 下一步建議

1. **設定 Channel Access Token**
2. **測試發送功能**（建議先建立測試端點）
3. **在測試環境驗證**
4. **調整提醒時機**（如果需要）
5. **加強 Dashboard 安全性**（生產環境）
6. **設定 Application Insights 監控**

---

## 💰 成本說明

- ✅ **Hangfire**：完全免費
- ✅ **SQL Server 儲存**：使用現有資料庫，只增加約 13 個表格（< 10MB）
- ✅ **運算資源**：使用現有的 App Service/Container App
- ✅ **LINE Messaging API**：
  - 免費方案：每月 500 則推播訊息
  - 付費方案：$5 USD 起

**總計：基本上零額外成本** 🎉

---

如有任何問題，請隨時詢問！
