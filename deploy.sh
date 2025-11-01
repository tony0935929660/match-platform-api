#!/bin/bash

# Match Platform API 部署腳本
# 使用方法: ./deploy.sh

set -e  # 遇到錯誤立即退出

echo "========================================="
echo "Match Platform API 部署腳本"
echo "========================================="

# 顏色定義
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# 檢查是否為 root 用戶
if [[ $EUID -eq 0 ]]; then
   echo -e "${RED}請不要以 root 用戶運行此腳本${NC}"
   exit 1
fi

# 檢查 Docker 是否安裝
if ! command -v docker &> /dev/null; then
    echo -e "${RED}Docker 未安裝，請先安裝 Docker${NC}"
    exit 1
fi

# 檢查 Docker Compose 是否安裝
if ! command -v docker-compose &> /dev/null; then
    echo -e "${RED}Docker Compose 未安裝，請先安裝 Docker Compose${NC}"
    exit 1
fi

# 檢查 Nginx 是否安裝
if ! command -v nginx &> /dev/null; then
    echo -e "${YELLOW}Nginx 未安裝，正在安裝...${NC}"
    sudo apt update
    sudo apt install -y nginx
fi

echo -e "${GREEN}1. 停止現有容器...${NC}"
docker-compose -f docker-compose.prod.yml down

echo -e "${GREEN}2. 清理舊映像...${NC}"
docker system prune -f

echo -e "${GREEN}3. 構建並啟動容器...${NC}"
docker-compose -f docker-compose.prod.yml up --build -d

echo -e "${GREEN}4. 等待服務啟動...${NC}"
sleep 30

echo -e "${GREEN}5. 檢查服務狀態...${NC}"
docker-compose -f docker-compose.prod.yml ps

echo -e "${GREEN}6. 檢查 API 健康狀態...${NC}"
if curl -f http://localhost:5115/swagger > /dev/null 2>&1; then
    echo -e "${GREEN}✓ API 服務正常運行${NC}"
else
    echo -e "${RED}✗ API 服務未正常啟動${NC}"
    echo "檢查日誌:"
    docker-compose -f docker-compose.prod.yml logs api
    exit 1
fi

echo -e "${GREEN}7. 配置 Nginx...${NC}"
# 備份現有配置
sudo cp /etc/nginx/sites-available/default /etc/nginx/sites-available/default.backup.$(date +%Y%m%d_%H%M%S)

# 複製新配置
sudo cp nginx.conf /etc/nginx/sites-available/matchplatform
sudo ln -sf /etc/nginx/sites-available/matchplatform /etc/nginx/sites-enabled/

# 測試 Nginx 配置
if sudo nginx -t; then
    echo -e "${GREEN}✓ Nginx 配置正確${NC}"
    sudo systemctl reload nginx
    echo -e "${GREEN}✓ Nginx 已重新載入${NC}"
else
    echo -e "${RED}✗ Nginx 配置錯誤${NC}"
    exit 1
fi

echo -e "${GREEN}8. 檢查防火牆設定...${NC}"
if command -v ufw &> /dev/null; then
    sudo ufw allow 80/tcp
    sudo ufw allow 443/tcp
    echo -e "${GREEN}✓ 防火牆規則已設定${NC}"
fi

echo "========================================="
echo -e "${GREEN}部署完成！${NC}"
echo "========================================="
echo "API 端點:"
echo "  - 本地訪問: http://localhost:5115/api"
echo "  - Nginx 代理: http://YOUR_SERVER_IP/api"
echo "  - Swagger UI: http://YOUR_SERVER_IP/swagger"
echo ""
echo "監控命令:"
echo "  - 查看容器狀態: docker-compose -f docker-compose.prod.yml ps"
echo "  - 查看 API 日誌: docker-compose -f docker-compose.prod.yml logs -f api"
echo "  - 查看資料庫日誌: docker-compose -f docker-compose.prod.yml logs -f sqlserver"
echo "  - 查看 Nginx 狀態: sudo systemctl status nginx"
echo ""
echo -e "${YELLOW}請記得:${NC}"
echo "1. 更新 nginx.conf 中的 server_name 為您的域名"
echo "2. 如果需要 HTTPS，請配置 SSL 證書"
echo "3. 定期備份資料庫數據"
echo "========================================="
