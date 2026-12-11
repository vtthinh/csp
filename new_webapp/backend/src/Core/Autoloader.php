<?php
declare(strict_types=1);

namespace App\Core;

/**
 * PSR-4 Autoloader gọn nhẹ, không phụ thuộc Composer CLI.
 */
final class Autoloader
{
    private static bool $registered = false;

    public static function register(string $baseDir): void
    {
        if (self::$registered) {
            return;
        }

        $prefix = 'App\\';
        $prefixLen = strlen($prefix);
        $baseDir = rtrim($baseDir, '/\\') . DIRECTORY_SEPARATOR;

        spl_autoload_register(static function (string $class) use ($prefix, $prefixLen, $baseDir): void {
            if (strncmp($prefix, $class, $prefixLen) !== 0) {
                return;
            }
            $relativeClass = substr($class, $prefixLen);
            $file = $baseDir . str_replace('\\', DIRECTORY_SEPARATOR, $relativeClass) . '.php';
            if (is_file($file)) {
                require_once $file;
            }
        });

        self::$registered = true;
    }
}
