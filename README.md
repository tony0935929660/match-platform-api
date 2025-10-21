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

### 訪問Swagger文檔

應用程式啟動後，訪問以下URL查看API文檔：

- **開發環境**: [http://localhost:5115/swagger](http://localhost:5115/swagger)
- **生產環境**: [https://your-domain.com/api-docs](https://your-domain.com/api-docs)

## API端點

### 認證相關

| 方法 | 端點 | 描述 | 授權 |
|------|------|------|------|
| POST | `/api/auth/line-login` | LINE第三方登入 | ❌ |
| GET | `/api/auth/me` | 獲取當前用戶資料 | ✅ |
| GET | `/api/auth/validate` | 驗證Token有效性 | ✅ |

### 使用範例

#### LINE登入

```bash
curl -X POST "http://localhost:5115/api/auth/line-login" \
  -H "Content-Type: application/json" \
  -d '{
    "accessToken": "your_line_access_token"
  }'
```

#### 獲取用戶資料

```bash
curl -X GET "http://localhost:5115/api/auth/me" \
  -H "Authorization: Bearer your_jwt_token"
```

## 數據模型

### User (用戶)
```csharp
public class User
{
    public int Id { get; set; }
    public string LineId { get; set; }      // LINE用戶ID
    public string Nickname { get; set; }    // 暱稱
    public string? Name { get; set; }       // 真實姓名
    public string? Phone { get; set; }      // 電話
    public string? Email { get; set; }      // 電子郵件
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### Match (媒合活動)
```csharp
public class Match
{
    public int Id { get; set; }
    public string Court { get; set; }           // 場地
    public Area Area { get; set; }              // 區域(枚舉)
    public string Address { get; set; }         // 地址
    public DateTime DateTime { get; set; }      // 媒合活動時間
    public decimal Price { get; set; }          // 總價格
    public decimal PricePerPeople { get; set; } // 每人價格
    public string? Remark { get; set; }         // 備註
}
```

### Participant (參與者)
```csharp
public class Participant
{
    public int Id { get; set; }
    public int MatchId { get; set; }    // 媒合活動ID
    public int UserId { get; set; }     // 用戶ID
    public Role Role { get; set; }      // 角色(枚舉)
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
