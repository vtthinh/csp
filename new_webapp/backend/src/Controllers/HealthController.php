<?php
declare(strict_types=1);

namespace App\Controllers;

use App\Core\Config;
use App\Core\Database;
use App\Core\Request;
use App\Core\Response;

final class HealthController
{
    public function check(Request $request): void
    {
        $dbOk = false;
        try {
            Database::pdo()->query('SELECT 1');
            $dbOk = true;
        } catch (\Throwable) {
            $dbOk = false;
        }

        Response::ok([
            'status' => $dbOk ? 'ok' : 'degraded',
            'database' => $dbOk,
            'php_version' => PHP_VERSION,
            'app_version' => (string) Config::get('app.version', '4.0.0-web'),
            'server_time' => date('Y-m-d H:i:s'),
        ]);
    }
}
