# Match Platform API - Linux 部署指南

## 前置要求

### 1. 安裝 Docker 和 Docker Compose
```bash
# Ubuntu/Debian
curl -fsSL https://get.docker.com -o get-docker.sh
sudo sh get-docker.sh
sudo usermod -aG docker $USER

# 安裝 Docker Compose
sudo curl -L "https://github.com/docker/compose/releases/download/v2.21.0/docker-compose-$(uname -s)-$(uname -m)" -o /usr/local/bin/docker-compose
sudo chmod +x /usr/local/bin/docker-compose

# 重新登入或執行
newgrp docker
```

### 2. 安裝 Nginx
```bash
# Ubuntu/Debian
sudo apt update
sudo apt install -y nginx

# CentOS/RHEL
sudo yum install -y nginx
# 或
sudo dnf install -y nginx
```

## 部署步驟

### 1. 克隆或上傳專案到伺服器
```bash
# 如果使用 Git
git clone https://github.com/your-username/match-platform-api.git
cd match-platform-api

# 或直接上傳文件到伺服器
```

### 2. 配置環境變數
```bash
cp .env.example .env
nano .env

# 修改以下重要設定：
# - SA_PASSWORD: 資料庫密碼
# - JWT_SECRET_KEY: JWT 密鑰
# - SERVER_NAME: 您的 IP 地址或域名
#   例如: SERVER_NAME=203.0.113.123 (替換為您的實際 IP)
#   或者: SERVER_NAME=your-domain.com (如果有域名)
#   或者: SERVER_NAME=_ (接受所有 IP/域名)
```

### 3. 執行部署腳本
```bash
chmod +x deploy.sh
./deploy.sh
```

### 4. 手動部署（如果不使用腳本）

#### a. 啟動 Docker 容器
```bash
docker-compose -f docker-compose.prod.yml up --build -d
```

#### b. 配置 Nginx
```bash
# 複製 Nginx 配置
sudo cp nginx.conf /etc/nginx/sites-available/matchplatform

# 啟用站點
sudo ln -s /etc/nginx/sites-available/matchplatform /etc/nginx/sites-enabled/

# 測試配置
sudo nginx -t

# 重新載入 Nginx
sudo systemctl reload nginx
```

#### c. 設定防火牆
```bash
# Ubuntu (UFW)
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp

# CentOS/RHEL (firewalld)
sudo firewall-cmd --permanent --add-port=80/tcp
sudo firewall-cmd --permanent --add-port=443/tcp
sudo firewall-cmd --reload
```

## 驗證部署

### 1. 檢查容器狀態
```bash
docker-compose -f docker-compose.prod.yml ps
```

### 2. 檢查 API 健康狀態
```bash
curl http://localhost:5115/health
curl http://YOUR_SERVER_IP/health
```

### 3. 訪問 Swagger UI
```
http://YOUR_SERVER_IP/swagger
```

## 監控和維護

### 查看日誌
```bash
# API 日誌
docker-compose -f docker-compose.prod.yml logs -f api

# 資料庫日誌
docker-compose -f docker-compose.prod.yml logs -f sqlserver

# Nginx 日誌
sudo tail -f /var/log/nginx/matchplatform_access.log
sudo tail -f /var/log/nginx/matchplatform_error.log
```

### 更新應用程式
```bash
# 拉取最新代碼
git pull origin main

# 重新構建和部署
docker-compose -f docker-compose.prod.yml down
docker-compose -f docker-compose.prod.yml up --build -d
```

### 備份資料庫
```bash
# 建立資料庫備份腳本
cat > backup_db.sh << 'EOF'
#!/bin/bash
BACKUP_DIR="/var/backups/matchplatform"
DATE=$(date +%Y%m%d_%H%M%S)
mkdir -p $BACKUP_DIR

docker exec matchplatform-sqlserver /opt/mssql-tools/bin/sqlcmd \
  -S localhost -U sa -P "Tony1234!@#" \
  -Q "BACKUP DATABASE [MatchPlatformDb] TO DISK = N'/var/opt/mssql/backup/MatchPlatformDb_${DATE}.bak'"

docker cp matchplatform-sqlserver:/var/opt/mssql/backup/MatchPlatformDb_${DATE}.bak \
  $BACKUP_DIR/MatchPlatformDb_${DATE}.bak

echo "資料庫備份完成: $BACKUP_DIR/MatchPlatformDb_${DATE}.bak"
EOF

chmod +x backup_db.sh
```

## SSL/HTTPS 設定（可選）

### 使用 Let's Encrypt 免費證書
```bash
# 安裝 Certbot
sudo apt install -y certbot python3-certbot-nginx

# 申請證書
sudo certbot --nginx -d your-domain.com

# 自動更新證書
sudo crontab -e
# 添加: 0 12 * * * /usr/bin/certbot renew --quiet
```

## 故障排除

### 常見問題

1. **容器無法啟動**
   ```bash
   # 檢查日誌
   docker-compose -f docker-compose.prod.yml logs
   
   # 檢查資源使用
   docker stats
   ```

2. **資料庫連接失敗**
   ```bash
   # 檢查 SQL Server 容器
   docker exec -it matchplatform-sqlserver /bin/bash
   /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P "Tony1234!@#"
   ```

3. **Nginx 502 錯誤**
   ```bash
   # 檢查 API 是否運行
   curl http://localhost:5115/health
   
   # 檢查 Nginx 配置
   sudo nginx -t
   ```

## 安全建議

1. 更改預設密碼
2. 使用強密碼和安全的 JWT 密鑰
3. 啟用防火牆
4. 定期更新系統和 Docker 映像
5. 設定 SSL/TLS 加密
6. 定期備份資料
7. 監控日誌文件
