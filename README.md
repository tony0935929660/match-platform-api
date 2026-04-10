# Match Platform API

媒合平台的後端API，提供LINE第三方登入功能。

## 功能特色

- ✅ LINE第三方登入整合
- ✅ JWT Token認證機制
- ✅ 自動用戶註冊
- ✅ RESTful API設計
- ✅ Entity Framework Core + SQL Server
- ✅ Swagger API文檔
- ✅ 現代C#語法 (.NET 9.0)

## 快速開始

### 前置需求

- .NET 9.0 SDK
- SQL Server (開發環境可使用localdb或Docker)
- LINE Developers Console帳號

### 安裝與設定

1. **克隆專案**
   ```bash
   git clone <repository-url>
   cd MatchPlatformApi
   ```

2. **設定數據庫連接字符串**
   
   修改 `appsettings.Development.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost,14330;Database=MatchPlatformDb_Dev;User Id=sa;Password=YourPassword;TrustServerCertificate=True"
     }
   }
   ```

3. **創建數據庫遷移**
   ```bash
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

4. **運行應用程式**
   ```bash
   dotnet run
   ```

### API 文檔

- **完整 API 文檔**: [API_DOCUMENTATION.md](./API_DOCUMENTATION.md)
- **Swagger 介面** (開發環境): [http://localhost:5115/swagger](http://localhost:5115/swagger)
- **Swagger 介面** (生產環境): [https://your-domain.com/api-docs](https://your-domain.com/api-docs)

## 主要功能

### 🔐 認證系統
- LINE 第三方登入
- JWT Token 認證
- 自動用戶註冊

### 👤 用戶管理  
- 用戶個人檔案管理
- 管理員功能
- 用戶權限控制

### 🎯 揪團系統
- 建立/更新/刪除揪團
- 參加/離開揪團
- 揪團列表與搜尋
- 參與者管理

### 🏪 商家管理
- 商家申請與審核
- 商家狀態管理

## 數據模型

詳細的 API 端點、請求/響應格式請參考 [API_DOCUMENTATION.md](./API_DOCUMENTATION.md)。

### User (用戶)
```csharp
public class User
{
    public int Id { get; set; }
    public string LineId { get; set; }      // LINE用戶ID
    public string? LineName { get; set; }   // LINE顯示名稱
    public string? Name { get; set; }       // 用戶自定義名稱
    public string? Phone { get; set; }      // 電話
    public string? Email { get; set; }      // 電子郵件
    public bool IsAdmin { get; set; }       // 管理員權限
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### Match (揪團活動)
```csharp
public class Match
{
    public int Id { get; set; }
    public string Court { get; set; }           // 場地
    public Area Area { get; set; }              // 區域(枚舉)
    public string Address { get; set; }         // 地址
    public DateTime DateTime { get; set; }      // 開始時間
    public DateTime EndDateTime { get; set; }   // 結束時間
    public int Price { get; set; }              // 費用
    public TimeUnit Unit { get; set; }          // 時間單位
    public int RequiredPeople { get; set; }     // 需要人數
    public float? MaxGrade { get; set; }        // 最高等級限制
    public float? MinGrade { get; set; }        // 最低等級限制
    public string? Remark { get; set; }         // 備註
}
```

### Participant (參與者)
```csharp
public class Participant
{
    public int Id { get; set; }
    public int MatchId { get; set; }    // 揪團活動ID
    public int UserId { get; set; }     // 用戶ID
    public Role Role { get; set; }      // 角色(枚舉)
}
```

### Merchant (商家)
```csharp
public class Merchant
{
    public int Id { get; set; }
    public int UserId { get; set; }             // 用戶ID
    public string BusinessName { get; set; }    // 商家名稱
    public string ContactPhone { get; set; }    // 聯絡電話
    public string BusinessAddress { get; set; } // 商家地址
    public string? Description { get; set; }    // 描述
    public MerchantStatus Status { get; set; }  // 審核狀態
}
```
## 枚舉類型

### Area (區域)
- 北北基
- 桃竹苗
- 中彰投
- 雲嘉南
- 高屏區
- 宜花東

### Role (角色)
- Host (主辦人)
- Participant (參與者)
- Alternative (候補)

### TimeUnit (時間單位)
- 次
- 小時  
- 天

### MerchantStatus (商家狀態)
- Pending (待審核)
- Approved (已通過)
- Rejected (已拒絕)

## 設定說明

### JWT設定

在 `appsettings.json` 中配置JWT設定：

```json
{
  "JwtSettings": {
    "SecretKey": "your-super-secure-secret-key",
    "Issuer": "MatchPlatformApi",
    "Audience": "MatchPlatformApi-Users"
  }
}
```

### LINE登入流程

1. 前端獲取LINE Access Token
2. 調用 `/api/auth/line-login` 端點
3. 後端驗證Line Token並獲取用戶資料
4. 如果用戶不存在，自動創建新用戶
5. 返回JWT Token給前端
6. 前端使用JWT Token進行後續API調用

### LIFF登入流程

1. 前端透過 LIFF SDK 取得 `idToken`
2. 調用 `/api/auth/liff-login` 端點，請求內容為 `{ "idToken": "<LINE ID Token>" }`
3. 後端呼叫 LINE Verify API 驗證 `idToken`
4. 驗證通過後，以 LINE `sub` 作為用戶識別建立或登入帳號
5. 回傳與 `/api/auth/line-login` 相同格式的 JWT 與使用者資料

### LINE Login 設定

LIFF `idToken` 驗證需要提供 LINE Login Channel ID，可透過以下任一方式設定：

- 環境變數 `LINE_CLIENT_ID`
- 設定檔 `LineLogin:ChannelId`

## 開發工具

- **Entity Framework Core Tools**: 用於數據庫遷移
- **Swagger**: API文檔和測試介面
- **JWT**: 身份驗證和授權

## 常用命令

```bash
# 創建新遷移
dotnet ef migrations add <MigrationName>

# 更新數據庫
dotnet ef database update

# 移除最後一次遷移
dotnet ef migrations remove

# 查看遷移歷史
dotnet ef migrations list

# 生成SQL腳本
dotnet ef script-migration
```

## 環境變數

建議在生產環境中使用環境變數來配置敏感資訊：

```bash
export JWT_SECRET_KEY="your-production-secret-key"
export DB_CONNECTION_STRING="your-production-db-connection"
```

## 貢獻指南

1. Fork本專案
2. 創建功能分支 (`git checkout -b feature/AmazingFeature`)
3. 提交變更 (`git commit -m 'Add some AmazingFeature'`)
4. 推送到分支 (`git push origin feature/AmazingFeature`)
5. 開啟Pull Request

## 授權

本專案採用 MIT 授權 - 詳見 [LICENSE](LICENSE) 文件
