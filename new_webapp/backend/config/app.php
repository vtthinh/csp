<?php
declare(strict_types=1);

/**
 * Cấu hình mặc định của Backend CNHQ (PHP 8.1+ thuần).
 * Để cấu hình DB & secret riêng trên máy local hoặc shared hosting:
 * copy file `config.local.example.php` thành `config.local.php` (không commit vào Git).
 * Trên shared hosting, có thể đặt `config.local.php` ở ngoài public_html và trỏ qua biến môi trường CNHQ_CONFIG_PATH.
 */
$defaults = [
    'app' => [
        'env' => 'development', // production | development
        'debug' => true,
        'timezone' => 'Asia/Ho_Chi_Minh',
        'version' => '4.0.0-web',
        'base_path' => '/api/v1',
    ],
    'db' => [
        'host' => '127.0.0.1',
        'port' => 3306,
        'database' => 'db_phongchungnhan',
        'username' => 'root',
        'password' => '',
        'charset' => 'utf8mb4',
    ],
    'session' => [
        'name' => 'CNHQ_SESSID',
        'lifetime' => 28800, // 8 giờ
        'path' => '/',
        'domain' => '',
        'secure' => false,   // Bật true trên HTTPS production
        'httponly' => true,
        'samesite' => 'Lax',
    ],
    'cors' => [
        'allowed_origins' => [
            'http://localhost:5173',
            'http://127.0.0.1:5173',
        ],
    ],
    'security' => [
        'migrate_secret_token' => 'CHANGE_ME_BEFORE_USING_WEB_MIGRATE',
        'default_passwords' => ['Pcn@12345', 'cnhq@12345'],
        'max_failed_attempts' => 5,
        'lockout_minutes' => 5,
        // Mốc khóa lũy tiến kiểu Apple: 5 lần -> 5 phút, 10 lần -> 20 phút, >=15 lần -> 60 phút
        'lockout_tiers' => [
            5 => 5,
            10 => 20,
            15 => 60,
        ],
    ],
];

$localConfigPath = getenv('CNHQ_CONFIG_PATH') ?: (__DIR__ . '/config.local.php');
if (is_file($localConfigPath)) {
    $local = require $localConfigPath;
    if (is_array($local)) {
        return array_replace_recursive($defaults, $local);
    }
}

return $defaults;
