<?php
declare(strict_types=1);

/**
 * Copy file này thành `config.local.php` và điền thông tin kết nối thực tế.
 * KHÔNG commit `config.local.php` lên Git.
 */
return [
    'app' => [
        'env' => 'development', // Đổi thành 'production' khi lên shared hosting
        'debug' => true,        // Đổi thành false trên production
    ],
    'db' => [
        'host' => '127.0.0.1',
        'port' => 3306,
        'database' => 'db_phongchungnhan',
        'username' => 'root',
        'password' => '',
    ],
    'session' => [
        'secure' => false, // Đổi thành true khi chạy HTTPS trên hosting
    ],
    'cors' => [
        'allowed_origins' => [
            'http://localhost:5173',
            'http://127.0.0.1:5173',
        ],
    ],
    'security' => [
        // Token bí mật để chạy cli/migrate_tblcnhq.php qua trình duyệt (?token=...)
        'migrate_secret_token' => 'cnhq-migrate-2026-secret-please-change',
    ],
];
