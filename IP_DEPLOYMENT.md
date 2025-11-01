# 使用 IP 地址部署指南

## 如果您沒有域名，可以直接使用伺服器 IP 地址

### 1. 確認您的伺服器 IP
```bash
# 查看公網 IP
curl ifconfig.me
# 或
curl ipinfo.io/ip

# 查看私網 IP
ip addr show
# 或
hostname -I
```

### 2. 修改 nginx.conf
```bash
# 方法 1: 接受任何 IP (推薦)
server_name _;

# 方法 2: 指定特定 IP
server_name 203.0.113.123;  # 替換為您的實際 IP
```

### 3. 訪問您的 API
```
# API 端點
http://YOUR_SERVER_IP/api

# Swagger 文檔
http://YOUR_SERVER_IP/swagger

# 健康檢查
http://YOUR_SERVER_IP/health
```

### 4. 前端 CORS 設定
如果您有前端應用，需要在前端配置中使用 IP：
```javascript
// 例如在 Next.js 中
const API_BASE_URL = 'http://203.0.113.123/api';
```

### 5. LINE LIFF 設定
在 LINE Developers Console 中：
- Endpoint URL: `http://YOUR_SERVER_IP`
- 確保 IP 在 LIFF 的允許域名清單中

### 6. 安全考量
使用 IP 地址時的注意事項：

#### 防火牆設定
```bash
# Ubuntu/Debian (UFW)
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw enable

# CentOS/RHEL (firewalld)
sudo firewall-cmd --permanent --add-port=80/tcp
sudo firewall-cmd --permanent --add-port=443/tcp
sudo firewall-cmd --reload
```

#### 安全標頭
已在 nginx.conf 中配置了基本的安全標頭，但使用 IP 時建議：
- 定期更換密碼
- 使用強密碼
- 考慮使用 VPN 或私有網路
- 監控訪問日誌

### 7. 未來升級到域名
當您有域名時，只需要：
1. 修改 nginx.conf 中的 `server_name`
2. 設定 DNS A 記錄指向您的 IP
3. 可選：申請 SSL 證書啟用 HTTPS

```bash
# 申請 Let's Encrypt 免費證書
sudo certbot --nginx -d your-domain.com
```

## 常見問題

### Q: 無法從外部訪問
A: 檢查：
- 雲服務商的安全組設定
- 伺服器防火牆設定
- Nginx 是否正常運行

### Q: API 正常但前端無法訪問
A: 可能是 CORS 問題，檢查：
- nginx.conf 中的 CORS 設定
- 前端的 API 基礎 URL
- 瀏覽器控制台的錯誤訊息

### Q: 如何使用 HTTPS
A: 沒有域名時：
- 可以使用自簽證書（瀏覽器會警告）
- 建議申請域名後使用 Let's Encrypt
