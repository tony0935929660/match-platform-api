# MatchPlatform API - Linux 生產環境部署指南

## 📋 系統需求

- Ubuntu 20.04+ 或 CentOS 8+
- Docker 20.10+
- Docker Compose 2.0+
- 至少 4GB RAM
- 至少 20GB 硬碟空間

## 🔧 環境準備

### 1. 安裝 Docker

> ⚠️ **注意**: 請根據你的 Linux 發行版選擇對應的安裝方法

#### 方法一：Ubuntu/Debian (推薦)
```bash
# 更新套件列表
sudo apt update

# 安裝必要套件
sudo apt install -y apt-transport-https ca-certificates curl gnupg lsb-release

# 新增 Docker 官方 GPG key
curl -fsSL https://download.docker.com/linux/ubuntu/gpg | sudo gpg --dearmor -o /usr/share/keyrings/docker-archive-keyring.gpg

# 新增 Docker repository
echo "deb [arc#### 查看完整 API 文檔
訪問 Swagger 文檔查看所有可用的 API：
```
# 透過 Nginx 代理訪問
http://167.179.66.184:8080/swagger

# 或直接訪問 API 服務
http://167.179.66.184:5000/swagger

# HTTPS 訪問（如果已設定）
https://167.179.66.184:8443/swagger
```ed-by=/usr/share/keyrings/docker-archive-keyring.gpg] https://download.docker.com/linux/ubuntu $(lsb_release -cs) stable" | sudo tee /etc/apt/sources.list.d/docker.list > /dev/null

# 更新套件列表
sudo apt update

# 安裝 Docker 和 Docker Compose
sudo apt install -y docker-ce docker-ce-cli containerd.io docker-compose-plugin

# 如果上面的 docker-compose-plugin 無法安裝，可以安裝傳統版本
sudo apt install -y docker-compose

# 啟動並設定開機自動啟動
sudo systemctl start docker
sudo systemctl enable docker

# 將使用者加入 docker 群組
sudo usermod -aG docker $USER

# 重新登入或執行以下命令使群組變更生效
newgrp docker
```

#### 方法二：CentOS/RHEL/Rocky Linux
```bash
# 安裝必要套件
sudo yum install -y yum-utils

# 新增 Docker repository
sudo yum-config-manager --add-repo https://download.docker.com/linux/centos/docker-ce.repo

# 安裝 Docker
sudo yum install -y docker-ce docker-ce-cli containerd.io docker-compose-plugin

# 啟動並設定開機自動啟動
sudo systemctl start docker
sudo systemctl enable docker

# 將使用者加入 docker 群組
sudo usermod -aG docker $USER

# 重新登入或執行以下命令使群組變更生效
newgrp docker
```

#### 方法三：簡易安裝 (適用於大部分 Linux 發行版)
```bash
# 使用 Docker 官方安裝腳本
curl -fsSL https://get.docker.com -o get-docker.sh
sudo sh get-docker.sh

# 安裝 Docker Compose
sudo curl -L "https://github.com/docker/compose/releases/latest/download/docker-compose-$(uname -s)-$(uname -m)" -o /usr/local/bin/docker-compose
sudo chmod +x /usr/local/bin/docker-compose

# 啟動並設定開機自動啟動
sudo systemctl start docker
sudo systemctl enable docker

# 將使用者加入 docker 群組
sudo usermod -aG docker $USER

# 重新登入或執行以下命令使群組變更生效
newgrp docker
```

### 2. 驗證安裝
```bash
# 檢查 Docker 版本
docker --version

# 檢查 Docker Compose 版本 (可能是以下其中一種命令)
docker compose version
# 或
docker-compose --version

# 如果遇到權限問題，可以臨時設定 socket 權限
sudo chmod 666 /var/run/docker.sock

# 測試 Docker 運行
docker run hello-world
```

### 3. SSH 設定 (如需從 Git 拉取代碼)
```bash
# 修正 SSH 目錄和 key 檔案權限
chmod 700 ~/.ssh
chmod 600 ~/.ssh/id_rsa_feng

# 啟動 SSH agent
eval "$(ssh-agent -s)"

# 添加 SSH key (替換為你的實際 key 檔名)
ssh-add ~/.ssh/id_rsa_feng

# 驗證 SSH key
ssh-add -l

# 測試 Git 連接
ssh -T git@github.com
```
# 或
docker-compose --version

# 測試 Docker 是否正常運作
docker run hello-world

# 檢查 Docker 服務狀態
sudo systemctl status docker
```

### 3. 如果遇到權限問題
```bash
# 如果出現 "permission denied" 錯誤，執行以下命令
sudo chmod 666 /var/run/docker.sock

# 或者重新登入讓群組變更生效
logout
# 重新 SSH 連線
```

## 📦 部署步驟

### 1. 準備項目文件
```bash
# 創建項目目錄
sudo mkdir -p /opt/matchplatform
sudo chown $USER:$USER /opt/matchplatform
cd /opt/matchplatform

# 上傳或複製項目文件到此目錄
# 需要的文件：
# - 所有源代碼文件
# - docker-compose.vm.yml
# - Dockerfile
# - nginx.conf
# - appsettings.Production.json
```

### 2. 設定環境變數（可選）
```bash
# 創建 .env 文件（如需自定義配置）
cat > .env << EOF
SA_PASSWORD=YourStrongPassword123!
DB_NAME=MatchPlatformDb_Prod
API_PORT=8080
WEB_PORT=80
# SQL Server 版本設定
# Express: 免費版本，適用於小型應用（預設）
# Developer: 開發版本，功能完整但僅供開發使用
# Standard: 標準版本，需要授權
MSSQL_PID=Express
EOF
```

**注意**: 虛擬機配置預設使用 SQL Server Express 版本，這是免費版本，適合生產環境的小型應用。

### 3. 啟動服務
```bash
# 進入項目目錄
cd /opt/matchplatform

# 啟動服務（第一次會自動建置映像）
docker compose -f docker-compose.vm.yml up -d

# 查看服務狀態
docker compose -f docker-compose.vm.yml ps

# 查看日誌
docker compose -f docker-compose.vm.yml logs -f
```

### 4. 驗證部署
```bash
# 檢查容器狀態
docker ps

# 測試 API 健康檢查
curl http://localhost:8080/health

# 測試 Nginx 代理
curl http://localhost/health

# 檢查 Swagger 文檔
curl http://localhost/swagger
```

## 🔍 常用管理命令

### 服務管理
```bash
# 啟動服務
docker compose -f docker-compose.vm.yml up -d

# 停止服務
docker compose -f docker-compose.vm.yml down

# 重啟服務
docker compose -f docker-compose.vm.yml restart

# 重新建置並啟動
docker compose -f docker-compose.vm.yml up --build -d

# 查看服務狀態
docker compose -f docker-compose.vm.yml ps
```

### 日誌管理
```bash
# 查看所有服務日誌
docker compose -f docker-compose.vm.yml logs

# 實時查看日誌
docker compose -f docker-compose.vm.yml logs -f

# 查看特定服務日誌
docker compose -f docker-compose.vm.yml logs api
docker compose -f docker-compose.vm.yml logs nginx
docker compose -f docker-compose.vm.yml logs sqlserver
```

### 資料庫管理
```bash
# 連接到 SQL Server 容器
docker exec -it matchplatform-sqlserver /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'Tony1234!'

# 備份資料庫
docker exec matchplatform-sqlserver /opt/mssql-tools/bin/sqlcmd \
  -S localhost -U sa -P 'Tony1234!' \
  -Q "BACKUP DATABASE MatchPlatformDb_Prod TO DISK = '/var/opt/mssql/backup/matchplatform_$(date +%Y%m%d_%H%M%S).bak'"

# 複製備份檔案到主機
docker cp matchplatform-sqlserver:/var/opt/mssql/backup/ ./backup/
```

## 🔧 系統配置

### 防火牆設定
```bash
# Ubuntu (UFW)
sudo ufw allow 8080/tcp  # 主要 Web 入口
sudo ufw allow 5000/tcp  # API 直接訪問
sudo ufw allow 1433/tcp  # 資料庫連接（可選）
sudo ufw enable

# CentOS (firewalld)
sudo firewall-cmd --permanent --add-port=8080/tcp
sudo firewall-cmd --permanent --add-port=5000/tcp
sudo firewall-cmd --permanent --add-port=1433/tcp
sudo firewall-cmd --reload
```

### 雲端平台安全群組設定
如果使用雲端服務 (Vultr/AWS/Azure/GCP)，需要在控制台設定：
- **Port 8080** (TCP) - 主要 Web 入口
- **Port 5000** (TCP) - API 直接訪問  
- **Port 1433** (TCP) - 資料庫連接（僅在需要外部連接時）

### 外部訪問地址
```bash
# 獲取公網 IP
curl ifconfig.me

# 訪問地址 (替換為你的公網 IP)
http://YOUR_PUBLIC_IP:8080         # 主要入口
http://YOUR_PUBLIC_IP:5000         # API 直接訪問
http://YOUR_PUBLIC_IP:8080/swagger # Swagger 文檔
```

### 系統服務設定（開機自動啟動）
```bash
# 創建 systemd 服務文件
sudo tee /etc/systemd/system/matchplatform.service > /dev/null <<EOF
[Unit]
Description=MatchPlatform API Service
Requires=docker.service
After=docker.service

[Service]
Type=oneshot
RemainAfterExit=yes
WorkingDirectory=/opt/matchplatform
ExecStart=/usr/bin/docker compose -f docker-compose.vm.yml up -d
ExecStop=/usr/bin/docker compose -f docker-compose.vm.yml down
TimeoutStartSec=0

[Install]
WantedBy=multi-user.target
EOF

# 啟用服務
sudo systemctl enable matchplatform.service
sudo systemctl start matchplatform.service
```

## 🚨 故障排除

### 常見問題

#### 0. Docker 權限問題
```bash
# 如果出現 "permission denied" 錯誤
sudo chmod 666 /var/run/docker.sock

# 或者重新加入 docker 群組
sudo usermod -aG docker $USER
newgrp docker

# 重啟 Docker 服務
sudo systemctl restart docker
```

#### 0.1. SSH Agent 問題
```bash
# 啟動 SSH agent
eval "$(ssh-agent -s)"

# 檢查正確的 key 檔名
ls -la ~/.ssh/

# 修正 SSH key 權限 (重要！)
chmod 600 ~/.ssh/id_rsa_feng
chmod 700 ~/.ssh

# 添加 SSH key (確認檔名正確)
ssh-add ~/.ssh/id_rsa_feng

# 如果 key 有密碼保護，會提示輸入密碼
# 驗證 key 已添加
ssh-add -l

# 測試 GitHub 連接
ssh -T git@github.com
```

#### 1. 容器無法啟動
```bash
# 檢查 Docker 狀態
sudo systemctl status docker

# 檢查容器日誌
docker compose -f docker-compose.vm.yml logs

# 檢查磁碟空間
df -h

# 清理 Docker 系統
docker system prune -f
```

#### 2. 資料庫連接失敗
```bash
# 檢查 SQL Server 容器狀態
docker logs matchplatform-sqlserver

# 測試資料庫連接
docker exec matchplatform-sqlserver /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'Tony1234!' -Q "SELECT @@VERSION"
```

#### 3. Nginx 502 錯誤
```bash
# 檢查 API 容器狀態
docker logs matchplatform-api

# 檢查 Nginx 配置
docker exec matchplatform-nginx nginx -t

# 重啟 Nginx
docker compose -f docker-compose.vm.yml restart nginx
```

## 📊 監控和維護

### 系統監控
```bash
# 查看資源使用情況
docker stats

# 查看磁碟使用
docker system df

# 定期清理
docker system prune -f
```

### 更新部署
```bash
# 拉取最新代碼
git pull

# 重新建置並部署
docker compose -f docker-compose.vm.yml down
docker compose -f docker-compose.vm.yml up --build -d
```

## 🌐 網路訪問

部署完成後，可以通過以下地址訪問：

- **主要入口**: `http://YOUR_SERVER_IP/`
- **API 文檔**: `http://YOUR_SERVER_IP/swagger`
- **API 健康檢查**: `http://YOUR_SERVER_IP/health`
- **直接 API 訪問**: `http://YOUR_SERVER_IP:8080`

## 🔐 安全建議

1. **更改預設密碼**: 修改 `appsettings.Production.json` 中的資料庫密碼
2. **設定 HTTPS**: 配置 SSL 證書
3. **限制網路訪問**: 設定防火牆規則
4. **定期備份**: 設定自動備份腳本
5. **日誌監控**: 設定日誌輪替和監控

## 📞 支援

如遇到問題，請檢查：
1. Docker 服務狀態
2. 容器日誌
3. 系統資源使用情況
4. 網路連接狀態

## 📡 外部 API 調用

### 可用的 API 端點
部署完成後，可以通過以下方式調用 API：

#### 主要端點
```bash
# 替換 YOUR_PUBLIC_IP 為你的虛擬機公網 IP
BASE_URL="http://YOUR_PUBLIC_IP:5000"  # 直接 API 訪問
# 或
BASE_URL="http://YOUR_PUBLIC_IP:8080"  # 通過 Nginx 代理

# 認證相關
POST /api/auth/line-login          # LINE 登入
POST /api/auth/test-login          # 測試登入

# 用戶相關  
GET  /api/users                    # 獲取所有用戶
GET  /api/users/{id}               # 獲取特定用戶
PUT  /api/users/{id}               # 更新用戶資訊

# 比賽相關
GET  /api/matches                  # 獲取所有比賽
GET  /api/matches/{id}             # 獲取特定比賽
POST /api/matches                  # 創建比賽
PUT  /api/matches/{id}             # 更新比賽
DELETE /api/matches/{id}           # 刪除比賽

# 商家相關
GET  /api/merchants                # 獲取所有商家
POST /api/merchants                # 創建商家
PUT  /api/merchants/{id}           # 更新商家
```

#### 調用範例
```bash
# 健康檢查
curl http://YOUR_PUBLIC_IP:5000/health

# 獲取所有比賽
curl http://YOUR_PUBLIC_IP:5000/api/matches

# LINE 登入
curl -X POST http://YOUR_PUBLIC_IP:5000/api/auth/line-login \
  -H "Content-Type: application/json" \
  -d '{"accessToken":"your_line_access_token"}'

# 創建比賽 (需要授權)
curl -X POST http://YOUR_PUBLIC_IP:5000/api/matches \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -d '{
    "title": "測試比賽",
    "description": "這是一個測試比賽",
    "location": "台北市",
    "startTime": "2024-12-01T10:00:00Z",
    "endTime": "2024-12-01T12:00:00Z",
    "maxParticipants": 10,
    "fee": 100,
    "unit": "Hour"
  }'
```

#### JavaScript 調用範例
```javascript
// 開發環境或直接 API 訪問
const BASE_URL = 'http://167.179.66.184:5000';

// 透過 Nginx 代理訪問（推薦）
const BASE_URL_PROXY = 'http://167.179.66.184:8080/api';

// HTTPS 訪問（如果已設定 SSL）
const BASE_URL_HTTPS = 'https://167.179.66.184:8443/api';

// 獲取比賽列表
const matches = await fetch(`${BASE_URL_PROXY}/matches`)
  .then(res => res.json());

// LINE 登入
const loginResponse = await fetch(`${BASE_URL_PROXY}/auth/line-login`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ accessToken: 'your_line_token' })
});
const { token } = await loginResponse.json();

// 創建比賽
const newMatch = await fetch(`${BASE_URL_PROXY}/matches`, {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${token}`
  },
  body: JSON.stringify({
    title: '新比賽',
    description: '比賽描述',
    location: '台北市',
    startTime: '2024-12-01T10:00:00Z',
    endTime: '2024-12-01T12:00:00Z',
    maxParticipants: 10,
    fee: 100,
    unit: 'Hour'
  })
});
```

#### 查看完整 API 文檔
訪問 Swagger 文檔查看所有可用的 API：
```
# 透過 Nginx 代理訪問
http://167.179.66.184/swagger

# 或直接訪問 API 服務
http://167.179.66.184:5000/swagger

# HTTPS 訪問（如果已設定）
https://167.179.66.184/swagger
```

## 🔒 HTTPS 設定 (可選但推薦)

### 準備工作

確保你的虛擬機已經按照前面的步驟成功部署並運行。

### 方法一：使用 Let's Encrypt 免費 SSL 證書 (推薦)

#### 1. 安裝 Certbot
```bash
# 更新套件列表
sudo apt update

# 安裝 Certbot
sudo apt install certbot python3-certbot-nginx -y
```

#### 2. 申請 SSL 證書
```bash
# 停止 Docker Nginx 容器避免端口衝突
docker compose -f docker-compose.vm.yml stop nginx

# 申請證書（替換 yourdomain.com 為你的實際域名）
sudo certbot certonly --standalone -d yourdomain.com

# 重新啟動 nginx 容器
docker compose -f docker-compose.vm.yml start nginx
```

#### 3. 設定證書自動更新
```bash
# 建立自動更新腳本
sudo crontab -e

# 添加以下行（每月檢查並更新證書）
0 3 1 * * /usr/bin/certbot renew --quiet && docker compose -f /path/to/your/project/docker-compose.vm.yml restart nginx
```

### 方法二：使用自簽名證書 (測試用)

如果你沒有域名或只是要測試，可以使用自簽名證書：

```bash
# 創建 SSL 目錄
mkdir -p ssl

# 生成自簽名證書
openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
    -keyout ssl/key.pem \
    -out ssl/cert.pem \
    -subj "/C=TW/ST=Taiwan/L=Taipei/O=MatchPlatform/CN=YOUR_PUBLIC_IP"

# 設定適當的權限
chmod 600 ssl/key.pem
chmod 644 ssl/cert.pem
```

### 方法三：使用購買的 SSL 證書

如果你有購買的 SSL 證書：

```bash
# 創建 SSL 目錄
mkdir -p ssl

# 將你的證書文件複製到以下位置：
# - SSL 證書: ssl/cert.pem
# - 私鑰: ssl/key.pem

# 設定適當的權限
chmod 600 ssl/key.pem
chmod 644 ssl/cert.pem
```

### 啟用 HTTPS

#### 1. 確認證書文件存在
```bash
# 檢查證書文件
ls -la ssl/
# 應該看到 cert.pem 和 key.pem
```

#### 2. 重新啟動服務
```bash
# 重新啟動所有服務
docker compose -f docker-compose.vm.yml down
docker compose -f docker-compose.vm.yml up -d

# 檢查服務狀態
docker compose -f docker-compose.vm.yml ps
```

#### 3. 開放防火牆端口
```bash
# 開放 HTTPS 端口
sudo ufw allow 443/tcp

# 檢查防火牆狀態
sudo ufw status
```

#### 4. 雲端平台設定

在你的雲端平台（如 Vultr）控制台添加安全群組規則：
- **Port 443** (TCP) - HTTPS 訪問

### 測試 HTTPS 連線

#### 1. 本地測試
```bash
# 測試 HTTPS API
curl -k https://localhost:8443/api/users

# 測試 HTTP 重定向
curl -I http://localhost:8080
# 應該返回 301 重定向到 HTTPS
```

#### 2. 外部測試
```bash
# 替換為你的域名或 IP
curl -k https://yourdomain.com:8443/api/users
curl -k https://167.179.66.184:8443/api/users

# 測試 Swagger UI
# 瀏覽器訪問: https://yourdomain.com:8443/swagger
```

### HTTPS 訪問地址

設定完成後，你的 API 將可以通過以下地址訪問：

- **HTTPS API**: `https://yourdomain.com:8443/api/` 或 `https://167.179.66.184:8443/api/`
- **HTTPS Swagger**: `https://yourdomain.com:8443/swagger` 或 `https://167.179.66.184:8443/swagger`
- **HTTP**: 自動重定向到 HTTPS (`http://167.179.66.184:8080` → `https://167.179.66.184:8443`)

### 故障排除

#### 檢查 Nginx 日誌
```bash
# 查看 Nginx 錯誤日誌
docker compose -f docker-compose.vm.yml logs nginx

# 查看詳細日誌
docker exec matchplatform-nginx cat /var/log/nginx/matchplatform_error.log
```

#### 檢查證書是否正確掛載
```bash
# 進入 Nginx 容器檢查證書
docker exec -it matchplatform-nginx ls -la /etc/nginx/ssl/

# 檢查證書內容
docker exec -it matchplatform-nginx openssl x509 -in /etc/nginx/ssl/cert.pem -text -noout
```

#### 常見問題

1. **502 Bad Gateway**: 檢查 API 容器是否正常運行
2. **SSL 證書錯誤**: 確認證書文件路徑和權限正確
3. **連線被拒絕**: 檢查防火牆和雲端安全群組設定

### 安全建議

1. **定期更新證書**: 使用 Let's Encrypt 的自動更新功能
2. **強化 SSL 配置**: nginx.conf 已包含安全的 SSL 配置
3. **監控證書到期**: 設定監控提醒證書即將到期
4. **使用 HSTS**: 考慮啟用 HTTP Strict Transport Security

---

## 📞 技術支援

如果在部署過程中遇到問題，請檢查：

1. 所有容器是否正常運行
2. 防火牆和安全群組設定
3. Docker 和 Docker Compose 版本
4. 伺服器資源使用情況
5. SSL 證書配置和有效性

## 📝 更新日誌

- **2024-11-04**: 新增 HTTPS 設定指南
- **2024-11-03**: 更新資料庫遷移步驟
- **2024-11-02**: 新增 CORS 配置和外部連線指南
- **2024-11-01**: 初始版本發布
