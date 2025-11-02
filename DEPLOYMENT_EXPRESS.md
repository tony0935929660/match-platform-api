# SQL Server Express 部署指南

## 🎯 **系統需求**

### 最低硬體需求：
- **記憶體**: 2GB RAM (最低 1.5GB)
- **CPU**: 1 vCPU
- **儲存**: 25GB SSD
- **作業系統**: Ubuntu 20.04+

### 推薦 Lightsail 方案：
- **$10/月**: 2GB RAM, 1 vCPU, 40GB SSD ✅
- **$20/月**: 4GB RAM, 2 vCPU, 60GB SSD ✅✅ (推薦)

## 🚀 **部署步驟**

### 1. **建立新的 Lightsail 實例**
```bash
# 選擇配置：
# - Platform: Linux/Unix
# - Blueprint: Ubuntu 20.04 LTS
# - Instance Plan: $10/月 (2GB RAM) 或以上
# - Instance Name: match-platform-express
```

### 2. **連線到新伺服器**
```bash
# 使用 Lightsail Console 的 SSH 或
ssh -i your-key.pem ubuntu@YOUR_SERVER_IP
```

### 3. **安裝必要軟體**
```bash
# 更新系統
sudo apt update && sudo apt upgrade -y

# 安裝 Docker
curl -fsSL https://get.docker.com -o get-docker.sh
sudo sh get-docker.sh
sudo usermod -aG docker $USER
newgrp docker

# 安裝 Docker Compose
sudo curl -L "https://github.com/docker/compose/releases/latest/download/docker-compose-$(uname -s)-$(uname -m)" -o /usr/local/bin/docker-compose
sudo chmod +x /usr/local/bin/docker-compose

# 安裝 Nginx
sudo apt install nginx -y

# 安裝其他工具
sudo apt install curl git -y
```

### 4. **部署 API**
```bash
# 建立專案目錄
sudo mkdir -p /var/www/html/match-platform
sudo chown $USER:$USER /var/www/html/match-platform
cd /var/www/html/match-platform

# 上傳您的專案檔案 (使用 git 或 scp)
# 方法1: Git (如果有 repository)
git clone YOUR_REPOSITORY_URL match-platform-api

# 方法2: 手動上傳 (使用 scp 從本地)
# scp -r /path/to/MatchPlatformApi ubuntu@YOUR_SERVER_IP:/var/www/html/match-platform/

cd match-platform-api

# 設定環境變數
cp .env.express.example .env
nano .env  # 編輯環境變數
```

### 5. **配置環境變數 (.env)**
```bash
# 生成強密碼
DB_PASSWORD=$(openssl rand -base64 32 | tr -d "=+/" | cut -c1-16)Sa1!
JWT_SECRET_KEY=$(openssl rand -base64 64 | tr -d "=+/" | cut -c1-64)

# 編輯 .env 檔案
cat > .env << EOF
DB_PASSWORD=${DB_PASSWORD}
JWT_SECRET_KEY=${JWT_SECRET_KEY}
EOF
```

### 6. **執行部署**
```bash
# 賦予執行權限
chmod +x deploy-express.sh

# 執行部署
./deploy-express.sh
```

### 7. **配置 Nginx 反向代理**
```bash
# 建立 Nginx 配置
sudo tee /etc/nginx/sites-available/match-platform << EOF
server {
    listen 80;
    server_name YOUR_SERVER_IP;

    location / {
        proxy_pass http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header Upgrade \$http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host \$host;
        proxy_set_header X-Real-IP \$remote_addr;
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto \$scheme;
        proxy_cache_bypass \$http_upgrade;
    }
}
EOF

# 啟用站點
sudo ln -s /etc/nginx/sites-available/match-platform /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl reload nginx
```

### 8. **設定防火牆**
```bash
# Lightsail 防火牆 (在 Console 中設定)
# - HTTP (80): 0.0.0.0/0
# - HTTPS (443): 0.0.0.0/0
# - SSH (22): 限制來源 IP

# 系統防火牆
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw allow 22/tcp
sudo ufw enable
```

## 🔍 **驗證部署**

```bash
# 檢查容器狀態
docker-compose -f docker-compose.express.yml ps

# 檢查記憶體使用
free -h

# 檢查 API 健康狀態
curl http://localhost:5000/health

# 檢查外部訪問
curl http://YOUR_SERVER_IP/health

# 查看日誌
docker-compose -f docker-compose.express.yml logs -f
```

## 🎯 **測試 API**

```bash
# 訪問 Swagger 文檔
http://YOUR_SERVER_IP/swagger

# 測試 API 端點
curl -X GET http://YOUR_SERVER_IP/api/health
```

## 📊 **監控與維護**

```bash
# 監控記憶體使用
watch -n 5 'free -h && echo "---" && docker stats --no-stream'

# 查看 SQL Server 狀態
docker exec -it matchplatform-sqlserver-express /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'YOUR_PASSWORD'

# 備份資料庫
docker exec matchplatform-sqlserver-express /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'YOUR_PASSWORD' -Q "BACKUP DATABASE MatchPlatformDB TO DISK = '/var/backups/MatchPlatformDB.bak'"
```

## ⚠️ **注意事項**

1. **記憶體監控**: 定期檢查記憶體使用，避免 OOM
2. **密碼安全**: 使用強密碼並定期更換
3. **備份**: 定期備份資料庫
4. **更新**: 定期更新系統和容器映像
5. **日誌**: 監控應用程式日誌查看錯誤

## 🆘 **常見問題**

### SQL Server 啟動失敗
```bash
# 檢查記憶體
free -h

# 檢查錯誤日誌
docker logs matchplatform-sqlserver-express

# 重新啟動服務
docker-compose -f docker-compose.express.yml restart sqlserver
```

### API 無法連接資料庫
```bash
# 檢查連接字串
docker-compose -f docker-compose.express.yml exec api env | grep ConnectionStrings

# 測試資料庫連接
docker exec matchplatform-sqlserver-express /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'YOUR_PASSWORD' -Q "SELECT 1"
```
