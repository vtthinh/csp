#!/usr/bin/env bash
set -euo pipefail

# ==============================================================================
# Script đóng gói 1 lệnh cho Shared Hosting (cPanel / DirectAdmin / Apache)
# Tạo thư mục sạch: new_webapp/dist_deploy/public_html/
# ==============================================================================

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DEPLOY_DIR="${ROOT_DIR}/dist_deploy"
PUBLIC_HTML="${DEPLOY_DIR}/public_html"
API_DIR="${PUBLIC_HTML}/api"

echo "1/4. Kiểm tra cú pháp toàn bộ file PHP Backend..."
find "${ROOT_DIR}/backend" -name "*.php" -print0 | xargs -0 -n 1 php -l >/dev/null
echo "     -> OK (0 lỗi cú pháp PHP)"

echo "2/4. Build production Frontend Vue 3..."
npm --prefix "${ROOT_DIR}/frontend" run build >/dev/null
echo "     -> OK (đã tạo frontend/dist)"

echo "3/4. Gom gói triển khai sạch vào dist_deploy/public_html/..."
rm -rf "${DEPLOY_DIR}"
mkdir -p "${PUBLIC_HTML}" "${API_DIR}/storage/logs" "${API_DIR}/storage/templates"

# Copy Vue SPA build vào gốc public_html/
cp -R "${ROOT_DIR}/frontend/dist/." "${PUBLIC_HTML}/"
cp "${ROOT_DIR}/.htaccess.root.example" "${PUBLIC_HTML}/.htaccess"

# Copy PHP Backend vào public_html/api/ (KHÔNG copy config.local.php chứa mật khẩu local)
cp -R "${ROOT_DIR}/backend/src" "${API_DIR}/"
cp -R "${ROOT_DIR}/backend/config" "${API_DIR}/"
rm -f "${API_DIR}/config/config.local.php"
cp -R "${ROOT_DIR}/backend/database" "${API_DIR}/"
cp -R "${ROOT_DIR}/backend/cli" "${API_DIR}/"
if [ -d "${ROOT_DIR}/backend/storage/templates" ]; then
  cp -R "${ROOT_DIR}/backend/storage/templates/." "${API_DIR}/storage/templates/" 2>/dev/null || true
fi
cp "${ROOT_DIR}/backend/public/index.php" "${API_DIR}/index.php"
cp "${ROOT_DIR}/backend/public/.htaccess" "${API_DIR}/.htaccess"

# Chỉnh đường dẫn relative trong api/index.php (do đã chuyển index.php lên cấp api/)
php -r '
$f = $argv[1];
$s = file_get_contents($f);
$s = str_replace("/../src/Core/Autoloader.php", "/src/Core/Autoloader.php", $s);
$s = str_replace("/../src", "/src", $s);
$s = str_replace("/../config/app.php", "/config/app.php", $s);
$s = str_replace("/../storage/logs", "/storage/logs", $s);
file_put_contents($f, $s);
' "${API_DIR}/index.php"

# Bảo vệ thư mục nội bộ không cho truy cập HTTP trực tiếp
for sub in src config database storage; do
  cat > "${API_DIR}/${sub}/.htaccess" <<'EOF'
Require all denied
EOF
done

echo "4/4. Kiểm tra lại cú pháp index.php sau đóng gói..."
php -l "${API_DIR}/index.php" >/dev/null

echo "================================================================="
echo " ĐÓNG GÓI SHARED HOSTING THÀNH CÔNG!"
echo " Thư mục upload lên Hosting: ${PUBLIC_HTML}"
echo " Lưu ý sau khi upload:"
echo "   1) Tạo file public_html/api/config/config.local.php từ config.local.example.php"
echo "   2) Cấp quyền ghi (chmod 775) cho public_html/api/storage/logs và storage/templates"
echo "================================================================="
