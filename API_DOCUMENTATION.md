# Match Platform API 文檔

**版本**: v1.0  
**最後更新**: 2025年11月20日  
**基礎 URL**: `http://localhost:5115/api` (開發) | `https://your-domain.com/api` (正式)

## 📋 目錄

- [認證系統](#認證系統)
- [用戶管理](#用戶管理)  
- [揪團管理](#揪團管理)
- [商家管理](#商家管理)
- [數據模型](#數據模型)
- [錯誤處理](#錯誤處理)

---

## 🔐 認證系統

### 認證方式
- **類型**: JWT Bearer Token
- **Header**: `Authorization: Bearer {token}`
- **過期時間**: 7天

### LINE 第三方登入

#### `POST /api/auth/line-login`

使用 LINE Access Token 進行第三方登入，自動註冊新用戶。

**請求體**:
```json
{
  "accessToken": "string"
}
```

**響應 (200 OK)**:
```json
{
  "success": true,
  "message": "Login successful",
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "user": {
      "id": 1,
      "lineId": "U1234567890abcdef",
      "lineName": "LINE顯示名稱",
      "name": "用戶自定義名稱",
      "phone": "0912345678",
      "email": "user@example.com",
      "isAdmin": false,
      "createdAt": "2025-11-20T00:00:00Z",
      "updatedAt": "2025-11-20T00:00:00Z"
    }
  }
}
```

**錯誤響應**:
- `400`: Access token 必填
- `401`: 無效的 LINE access token
- `500`: 系統錯誤

---

## 👤 用戶管理

### 取得用戶個人檔案

#### `GET /api/users/profile`
**需要認證**: ✅

取得當前登入用戶的完整個人資料。

**響應 (200 OK)**:
```json
{
  "success": true,
  "data": {
    "id": 1,
    "lineId": "U1234567890abcdef",
    "lineName": "LINE顯示名稱",
    "name": "用戶自定義名稱", 
    "phone": "0912345678",
    "email": "user@example.com",
    "isAdmin": false,
    "createdAt": "2025-11-20T00:00:00Z",
    "updatedAt": "2025-11-20T00:00:00Z"
  }
}
```

### 更新用戶資料

#### `PUT /api/users/profile`
**需要認證**: ✅

更新當前用戶的個人資料。

**請求體**:
```json
{
  "name": "新的用戶名稱",
  "phone": "0987654321",
  "email": "newemail@example.com"
}
```

**響應 (200 OK)**:
```json
{
  "success": true,
  "message": "用戶資料更新成功",
  "data": {
    // 更新後的用戶資料
  }
}
```

### 管理員功能

#### `GET /api/users`
**需要認證**: ✅ **需要管理員權限**: ✅

取得所有用戶列表（僅限管理員）。

#### `GET /api/users/{id}`
**需要認證**: ✅ **需要管理員權限**: ✅

取得指定用戶資料（僅限管理員）。

#### `PUT /api/users/{id}/admin`
**需要認證**: ✅ **需要管理員權限**: ✅

更新指定用戶資料，包括管理員權限（僅限管理員）。

---

## 🎯 揪團管理

### 建立揪團

#### `POST /api/matches`
**需要認證**: ✅

建立新的揪團活動。

**請求體**:
```json
{
  "court": "台北市立網球場",
  "area": "北北基",
  "address": "台北市信義區市府路1號",
  "dateTime": "2025-11-25T14:00:00Z",
  "endDateTime": "2025-11-25T16:00:00Z",
  "price": 800,
  "unit": "次",
  "requiredPeople": 4,
  "maxGrade": 5.0,
  "minGrade": 3.0,
  "remark": "歡迎新手參加"
}
```

**欄位說明**:
- `area`: 枚舉值 ["北北基", "桃竹苗", "中彰投", "雲嘉南", "高屏區", "宜花東"]
- `unit`: 枚舉值 ["次", "小時", "天"]
- `dateTime`: 活動開始時間 (必須為未來時間)
- `endDateTime`: 活動結束時間 (必須晚於開始時間)
- `maxGrade`/`minGrade`: 等級限制 (1.0-5.0)

**響應 (200 OK)**:
```json
{
  "success": true,
  "message": "Match created successfully",
  "data": {
    "id": 1,
    "court": "台北市立網球場",
    "area": "北北基", 
    "address": "台北市信義區市府路1號",
    "dateTime": "2025-11-25T14:00:00Z",
    "endDateTime": "2025-11-25T16:00:00Z",
    "price": 800,
    "unit": "次",
    "requiredPeople": 4,
    "maxGrade": 5.0,
    "minGrade": 3.0,
    "remark": "歡迎新手參加",
    "createdAt": "2025-11-20T00:00:00Z",
    "updatedAt": "2025-11-20T00:00:00Z",
    "userRole": "Host"
  }
}
```

### 取得揪團詳情

#### `GET /api/matches/{id}`
**需要認證**: ❌ (可選)

取得指定揪團的詳細資料。如果已登入，會顯示當前用戶在該揪團的角色。

**響應 (200 OK)**:
```json
{
  "success": true,
  "data": {
    // MatchResponse 格式（同建立揪團響應）
    "userRole": "Participant"  // 如果已登入且已參加
  }
}
```

### 取得揪團列表

#### `GET /api/matches`
**需要認證**: ❌ (可選)

取得揪團列表，支援分頁和篩選。

**查詢參數**:
- `area`: 地區篩選 (可選)
- `minPrice`: 最低價格 (可選)
- `maxPrice`: 最高價格 (可選)
- `startDate`: 開始日期篩選 (可選)
- `endDate`: 結束日期篩選 (可選)
- `pageNumber`: 頁碼 (預設: 1)
- `pageSize`: 每頁筆數 (預設: 10，最大: 50)

**範例**: `/api/matches?area=北北基&minPrice=500&pageNumber=1&pageSize=10`

**響應 (200 OK)**:
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": 1,
        "court": "台北市立網球場",
        "address": "台北市信義區市府路1號",
        "host": "主辦人名稱",
        "participants": ["參加者1", "參加者2"],
        "maxGrade": 5.0,
        "minGrade": 3.0,
        "price": 800,
        "unit": "次",
        "dateTime": "2025-11-25T14:00:00Z",
        "endDateTime": "2025-11-25T16:00:00Z",
        "remark": "歡迎新手參加",
        "requiredPeople": 4,
        "userRole": "Host"
      }
    ],
    "totalCount": 25,
    "pageNumber": 1,
    "pageSize": 10,
    "totalPages": 3
  }
}
```

### 參加揪團

#### `POST /api/matches/{id}/join`
**需要認證**: ✅

參加指定的揪團活動。

**響應 (200 OK)**:
```json
{
  "success": true,
  "message": "成功參加揪團",
  "data": {
    "success": true,
    "message": "成功加入揪團！",
    "role": "Participant",
    "currentParticipants": 3,
    "requiredPeople": 4
  }
}
```

**錯誤響應**:
- `400`: 人數已滿、重複參加、等級不符等
- `404`: 揪團不存在

### 離開揪團

#### `DELETE /api/matches/{id}/leave`
**需要認證**: ✅

離開指定的揪團活動。

**響應 (200 OK)**:
```json
{
  "success": true,
  "message": "成功離開揪團"
}
```

### 取得揪團參與者

#### `GET /api/matches/{id}/participants`
**需要認證**: ✅

取得指定揪團的參與者列表。

**響應 (200 OK)**:
```json
{
  "success": true,
  "data": [
    {
      "id": 1,
      "userId": 1,
      "username": "參與者名稱",
      "phone": "0912345678",
      "role": "Host",
      "createdAt": "2025-11-20T00:00:00Z"
    }
  ]
}
```

### 更新揪團

#### `PUT /api/matches/{id}`
**需要認證**: ✅ **權限**: 僅限主辦人

更新揪團資料。

**請求體**: 與建立揪團相同，但所有欄位皆為可選。

### 刪除揪團

#### `DELETE /api/matches/{id}`
**需要認證**: ✅ **權限**: 僅限主辦人

刪除指定揪團。

---

## 🏪 商家管理

### 申請成為商家

#### `POST /api/merchants/apply`
**需要認證**: ✅

申請成為商家，提交審核。

**請求體**:
```json
{
  "businessName": "商家名稱",
  "contactPhone": "0912345678",
  "businessAddress": "商家地址",
  "description": "商家描述"
}
```

### 商家管理功能（管理員）

#### `GET /api/merchants/pending`
**需要認證**: ✅ **需要管理員權限**: ✅

取得待審核的商家申請列表。

#### `PUT /api/merchants/{id}/approve`
**需要認證**: ✅ **需要管理員權限**: ✅

審核通過商家申請。

#### `PUT /api/merchants/{id}/reject`
**需要認證**: ✅ **需要管理員權限**: ✅

拒絕商家申請。

---

## 📊 數據模型

### 枚舉類型

#### Area (地區)
```
"北北基" | "桃竹苗" | "中彰投" | "雲嘉南" | "高屏區" | "宜花東"
```

#### Role (角色)
```
"Host" | "Participant" | "Alternative"
```

#### TimeUnit (時間單位)  
```
"次" | "小時" | "天"
```

#### MerchantStatus (商家狀態)
```
"Pending" | "Approved" | "Rejected"
```

### 用戶模型
```json
{
  "id": "integer",
  "lineId": "string",
  "lineName": "string | null",
  "name": "string | null", 
  "phone": "string | null",
  "email": "string | null",
  "isAdmin": "boolean",
  "createdAt": "datetime",
  "updatedAt": "datetime"
}
```

### 揪團模型  
```json
{
  "id": "integer",
  "court": "string",
  "area": "Area",
  "address": "string", 
  "dateTime": "datetime",
  "endDateTime": "datetime",
  "price": "integer",
  "unit": "TimeUnit",
  "requiredPeople": "integer",
  "maxGrade": "float | null",
  "minGrade": "float | null", 
  "remark": "string | null",
  "createdAt": "datetime",
  "updatedAt": "datetime"
}
```

---

## ❌ 錯誤處理

### HTTP 狀態碼

- **200**: 操作成功
- **400**: 請求參數錯誤
- **401**: 未授權 (需要登入)
- **403**: 權限不足 
- **404**: 資源不存在
- **500**: 伺服器內部錯誤

### 錯誤響應格式

```json
{
  "success": false,
  "message": "錯誤描述",
  "errors": {
    "field": ["驗證錯誤訊息"]
  }
}
```

### 常見錯誤訊息

- **401 Unauthorized**: `"登入憑證無效，請重新登入"`
- **400 Bad Request**: `"輸入資料不正確，請檢查必填欄位"`
- **403 Forbidden**: `"權限不足，無法執行此操作"`
- **404 Not Found**: `"資源不存在"`

---

## 🚀 快速開始

### 1. 取得 LINE Access Token
參考 [LINE Login API](https://developers.line.biz/en/docs/line-login/) 文檔

### 2. 登入並取得 JWT Token
```bash
curl -X POST "http://localhost:5115/api/auth/line-login" \
  -H "Content-Type: application/json" \
  -d '{"accessToken": "your_line_access_token"}'
```

### 3. 使用 JWT Token 調用 API
```bash
curl -X GET "http://localhost:5115/api/users/profile" \
  -H "Authorization: Bearer your_jwt_token"
```

### 4. 建立揪團
```bash
curl -X POST "http://localhost:5115/api/matches" \
  -H "Authorization: Bearer your_jwt_token" \
  -H "Content-Type: application/json" \
  -d '{
    "court": "台北網球場",
    "area": "北北基",
    "address": "台北市信義區",
    "dateTime": "2025-11-25T14:00:00Z", 
    "endDateTime": "2025-11-25T16:00:00Z",
    "price": 800,
    "unit": "次",
    "requiredPeople": 4
  }'
```

---

## 📝 更新日誌

### v1.0 (2025-11-20)
- ✅ 新增 EndDateTime 欄位到 Match 模型
- ✅ 優化用戶欄位結構 (Name/LineName 分離)
- ✅ 完善 API 錯誤處理和響應格式
- ✅ 新增商家管理功能
- ✅ 改善資料庫遷移機制
