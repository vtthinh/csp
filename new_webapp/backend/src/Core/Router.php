<?php
declare(strict_types=1);

namespace App\Core;

final class Router
{
    /**
     * @var array<int, array{
     *   method: string,
     *   pattern: string,
     *   regex: string,
     *   paramNames: array<int, string>,
     *   handler: callable,
     *   middlewares: array<int, callable>
     * }>
     */
    private array $routes = [];

    /**
     * @param array<int, callable> $middlewares
     */
    public function add(string $method, string $pattern, callable $handler, array $middlewares = []): void
    {
        $normalized = '/' . trim($pattern, '/');
        $paramNames = [];
        $regex = preg_replace_callback('/\{([a-zA-Z_][a-zA-Z0-9_]*)\}/', static function (array $m) use (&$paramNames): string {
            $paramNames[] = $m[1];
            return '([^/]+)';
        }, $normalized);

        $this->routes[] = [
            'method' => strtoupper($method),
            'pattern' => $normalized,
            'regex' => '#^' . $regex . '$#',
            'paramNames' => $paramNames,
            'handler' => $handler,
            'middlewares' => $middlewares,
        ];
    }

    /** @param array<int, callable> $middlewares */
    public function get(string $pattern, callable $handler, array $middlewares = []): void
    {
        $this->add('GET', $pattern, $handler, $middlewares);
    }

    /** @param array<int, callable> $middlewares */
    public function post(string $pattern, callable $handler, array $middlewares = []): void
    {
        $this->add('POST', $pattern, $handler, $middlewares);
    }

    /** @param array<int, callable> $middlewares */
    public function put(string $pattern, callable $handler, array $middlewares = []): void
    {
        $this->add('PUT', $pattern, $handler, $middlewares);
    }

    /** @param array<int, callable> $middlewares */
    public function patch(string $pattern, callable $handler, array $middlewares = []): void
    {
        $this->add('PATCH', $pattern, $handler, $middlewares);
    }

    /** @param array<int, callable> $middlewares */
    public function delete(string $pattern, callable $handler, array $middlewares = []): void
    {
        $this->add('DELETE', $pattern, $handler, $middlewares);
    }

    public function dispatch(Request $request): void
    {
        $matchedPath = false;
        foreach ($this->routes as $route) {
            if (preg_match($route['regex'], $request->path, $matches) === 1) {
                $matchedPath = true;
                if ($route['method'] !== $request->method) {
                    continue;
                }

                $params = [];
                foreach ($route['paramNames'] as $idx => $name) {
                    $params[$name] = urldecode($matches[$idx + 1]);
                }
                $request->params = $params;

                foreach ($route['middlewares'] as $middleware) {
                    $middleware($request);
                }

                ($route['handler'])($request);
                return;
            }
        }

        if ($matchedPath) {
            Response::error('METHOD_NOT_ALLOWED', 'Phương thức HTTP không được hỗ trợ cho endpoint này.', 405);
        }

        Response::error('NOT_FOUND', 'Không tìm thấy đường dẫn API: ' . $request->path, 404);
    }
}
