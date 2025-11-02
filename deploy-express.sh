#!/bin/bash

echo "========================================="
echo "Match Platform API 部署腳本 (SQL Server Express)"
echo "========================================="

# 檢查系統記憶體
TOTAL_MEM=$(free -m | awk 'NR==2{printf "%.0f", $2}')
echo "系統總記憶體: ${TOTAL_MEM}MB"

if [ "$TOTAL_MEM" -lt 1800 ]; then
    echo "⚠️  警告：系統記憶體 (${TOTAL_MEM}MB) 可能不足以運行 SQL Server Express"
    echo "建議至少 2GB (2048MB) 記憶體"
    echo "是否繼續部署？(y/N)"
    read -r continue_deploy
    if [[ ! "$continue_deploy" =~ ^[Yy]$ ]]; then
        echo "部署已取消"
        exit 1
    fi
fi

# 檢查 .env 檔案
if [ ! -f .env ]; then
    echo "❌ 錯誤：找不到 .env 檔案"
    echo "請先複製 .env.express.example 到 .env 並設定必要的環境變數"
    echo "執行: cp .env.express.example .env"
    exit 1
fi

# 載入環境變數
set -a
source .env
set +a

# 驗證必要環境變數
if [ -z "$DB_PASSWORD" ] || [ -z "$JWT_SECRET_KEY" ]; then
    echo "❌ 錯誤：必要的環境變數未設定"
    echo "請檢查 .env 檔案中的 DB_PASSWORD 和 JWT_SECRET_KEY"
    exit 1
fi

# 停止現有容器
echo "1. 停止現有容器..."
docker-compose -f docker-compose.express.yml down --remove-orphans

# 清理舊映像
echo "2. 清理舊映像..."
docker system prune -f

# 構建並啟動容器
echo "3. 構建並啟動容器..."
docker-compose -f docker-compose.express.yml up --build -d

# 等待服務啟動
echo "4. 等待 SQL Server 啟動..."
echo "這可能需要 1-2 分鐘，請耐心等待..."

# 檢查 SQL Server 健康狀態
for i in {1..60}; do
    if docker-compose -f docker-compose.express.yml ps | grep -q "healthy"; then
        echo "✅ SQL Server Express 已啟動"
        break
    fi
    echo "等待 SQL Server 啟動... ($i/60)"
    sleep 5
done

# 等待 API 啟動
echo "5. 等待 API 啟動..."
for i in {1..30}; do
    if curl -f http://localhost:5000/health 2>/dev/null; then
        echo "✅ API 服務已啟動並運行正常"
        break
    fi
    echo "等待 API 啟動... ($i/30)"
    sleep 2
done

# 檢查容器狀態
echo "6. 檢查容器狀態..."
docker-compose -f docker-compose.express.yml ps

# 檢查記憶體使用
echo "7. 檢查記憶體使用..."
free -h

echo "========================================="
echo "部署完成！"
echo "API 地址：http://localhost:5000"
echo "外部訪問：http://$(curl -s ifconfig.me):80"
echo "資料庫：SQL Server Express 2019"
echo "Swagger 文檔：http://localhost:5000/swagger"
echo "========================================="

# 顯示日誌
echo "顯示最新日誌..."
docker-compose -f docker-compose.express.yml logs --tail=20
