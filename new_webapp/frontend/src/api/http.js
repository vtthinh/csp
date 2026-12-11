/**
 * HTTP Client tập trung cho Backend PHP 8.1 REST API (/api/v1).
 * - Tự động gửi Cookie phiên (credentials: 'include')
 * - Tự động gắn X-CSRF-Token cho mọi method ghi (POST/PUT/PATCH/DELETE)
 * - Xử lý tập trung lỗi 401 (hết phiên), 403 (không đủ quyền), 409 (xung đột trạng thái)
 */

const API_BASE = import.meta.env.VITE_API_BASE || '/api/v1'

let csrfTokenGetter = () => ''
let portalCsrfTokenGetter = () => ''
let onUnauthorizedHandler = null
let onPortalUnauthorizedHandler = null
let onForbiddenHandler = null
let onConflictHandler = null
let lastApiError = null

export function getLastApiError() {
  return lastApiError
}

export function clearLastApiError() {
  lastApiError = null
}

function recordApiError(method, path, err) {
  if (err && err.status !== 401) {
    lastApiError = {
      method: String(method || '').toUpperCase(),
      path: String(path || ''),
      status: err.status ?? 0,
      code: err.code || 'UNKNOWN',
      message: err.message || '',
      at: new Date().toLocaleString('vi-VN'),
    }
  }
}

export function configureHttpClient({
  getCsrfToken,
  getPortalCsrfToken,
  onUnauthorized,
  onPortalUnauthorized,
  onForbidden,
  onConflict,
} = {}) {
  if (typeof getCsrfToken === 'function') csrfTokenGetter = getCsrfToken
  if (typeof getPortalCsrfToken === 'function') portalCsrfTokenGetter = getPortalCsrfToken
  if (typeof onUnauthorized === 'function') onUnauthorizedHandler = onUnauthorized
  if (typeof onPortalUnauthorized === 'function') onPortalUnauthorizedHandler = onPortalUnauthorized
  if (typeof onForbidden === 'function') onForbiddenHandler = onForbidden
  if (typeof onConflict === 'function') onConflictHandler = onConflict
}

export class ApiError extends Error {
  constructor(message, { status = 0, code = 'UNKNOWN_ERROR', details = null } = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.details = details
  }
}

async function request(method, path, { data = null, params = null, headers = {}, silent = false, withMeta = false } = {}) {
  let url = `${API_BASE}${path.startsWith('/') ? path : `/${path}`}`

  if (params && typeof params === 'object') {
    const qs = new URLSearchParams()
    Object.entries(params).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') {
        qs.append(k, String(v))
      }
    })
    const queryString = qs.toString()
    if (queryString) {
      url += (url.includes('?') ? '&' : '?') + queryString
    }
  }

  const finalHeaders = {
    Accept: 'application/json',
    ...headers,
  }

  const isPortal = path.startsWith('/portal')
  const upperMethod = method.toUpperCase()
  const isMutating = ['POST', 'PUT', 'PATCH', 'DELETE'].includes(upperMethod)

  if (isMutating) {
    if (isPortal) {
      const pToken = portalCsrfTokenGetter()
      if (pToken) {
        finalHeaders['X-Portal-CSRF-Token'] = pToken
      }
    } else {
      const token = csrfTokenGetter()
      if (token) {
        finalHeaders['X-CSRF-Token'] = token
      }
    }
  }

  const fetchOptions = {
    method: upperMethod,
    credentials: 'include',
    headers: finalHeaders,
  }

  if (data !== null && isMutating) {
    if (data instanceof FormData) {
      fetchOptions.body = data
    } else {
      finalHeaders['Content-Type'] = 'application/json'
      fetchOptions.body = JSON.stringify(data)
    }
  }

  let response
  try {
    response = await fetch(url, fetchOptions)
  } catch {
    const netErr = new ApiError('Không thể kết nối tới máy chủ API. Vui lòng kiểm tra mạng hoặc cấu hình server.', {
      status: 0,
      code: 'NETWORK_ERROR',
    })
    if (!silent) recordApiError(upperMethod, path, netErr)
    throw netErr
  }

  let payload = null
  const contentType = response.headers.get('content-type') || ''
  const rawText = await response.text().catch(() => '')
  if (rawText !== '') {
    try {
      payload = JSON.parse(rawText)
    } catch {
      payload = null
    }
  }

  if (!response.ok || (payload && payload.success === false)) {
    const errObj = payload?.error || {}
    const fallbackSnippet = rawText && !contentType.includes('application/json')
      ? ` — ${rawText.replace(/<[^>]+>/g, ' ').trim().slice(0, 140)}`
      : ''
    const apiErr = new ApiError(errObj.message || `Lỗi máy chủ (HTTP ${response.status})${fallbackSnippet}`, {
      status: response.status,
      code: errObj.code || `HTTP_${response.status}`,
      details: errObj.details || null,
    })

    if (!silent) {
      if (response.status === 401) {
        if (isPortal && onPortalUnauthorizedHandler) {
          onPortalUnauthorizedHandler(apiErr, path)
        } else if (!isPortal && onUnauthorizedHandler) {
          onUnauthorizedHandler(apiErr, path)
        }
      } else if (response.status === 403 && onForbiddenHandler) {
        onForbiddenHandler(apiErr, path)
      } else if (response.status === 409 && onConflictHandler) {
        onConflictHandler(apiErr, path)
      }
      recordApiError(upperMethod, path, apiErr)
    }

    throw apiErr
  }

  if (payload === null) {
    const snippet = rawText.replace(/<[^>]+>/g, ' ').trim().slice(0, 160)
    const parseErr = new ApiError(
      snippet
        ? `Máy chủ API trả về dữ liệu không phải JSON: ${snippet}`
        : `Máy chủ API trả về phản hồi rỗng (HTTP ${response.status}).`,
      {
        status: response.status,
        code: 'INVALID_JSON_RESPONSE',
      },
    )
    if (!silent) recordApiError(upperMethod, path, parseErr)
    throw parseErr
  }

  if (withMeta) {
    return {
      data: payload?.data ?? payload,
      meta: payload?.meta ?? null,
    }
  }

  return payload?.data ?? payload
}

async function download(path, params = {}, fallbackFilename = 'export.bin') {
  let url = `${API_BASE}${path.startsWith('/') ? path : `/${path}`}`

  if (params && typeof params === 'object') {
    const qs = new URLSearchParams()
    Object.entries(params).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') {
        qs.append(k, String(v))
      }
    })
    const queryString = qs.toString()
    if (queryString) {
      url += (url.includes('?') ? '&' : '?') + queryString
    }
  }

  let response
  try {
    response = await fetch(url, {
      method: 'GET',
      credentials: 'include',
    })
  } catch {
    throw new ApiError('Không thể kết nối tới máy chủ API để tải tệp.', {
      status: 0,
      code: 'NETWORK_ERROR',
    })
  }

  const contentType = response.headers.get('content-type') || ''
  if (!response.ok || contentType.includes('application/json')) {
    const payload = await response.json().catch(() => null)
    const errObj = payload?.error || {}
    const apiErr = new ApiError(errObj.message || `Không thể tải tệp (HTTP ${response.status})`, {
      status: response.status,
      code: errObj.code || `HTTP_${response.status}`,
    })
    if (response.status === 401) {
      if (path.startsWith('/portal') && onPortalUnauthorizedHandler) {
        onPortalUnauthorizedHandler(apiErr, path)
      } else if (!path.startsWith('/portal') && onUnauthorizedHandler) {
        onUnauthorizedHandler(apiErr, path)
      }
    }
    if (response.status === 403 && onForbiddenHandler) onForbiddenHandler(apiErr, path)
    if (response.status === 409 && onConflictHandler) onConflictHandler(apiErr, path)
    throw apiErr
  }

  const disposition = response.headers.get('content-disposition') || ''
  let filename = fallbackFilename
  const match = disposition.match(/filename\*?=(?:UTF-8''|")?([^";\n]+)/i)
  if (match && match[1]) {
    filename = decodeURIComponent(match[1].replace(/"/g, '').trim())
  }

  const blob = await response.blob()
  const blobUrl = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = blobUrl
  link.download = filename
  document.body.appendChild(link)
  link.click()
  document.body.removeChild(link)
  setTimeout(() => URL.revokeObjectURL(blobUrl), 2000)

  return filename
}

export const http = {
  get: (path, options = {}) => request('GET', path, options),
  post: (path, data = null, options = {}) => request('POST', path, { ...options, data }),
  put: (path, data = null, options = {}) => request('PUT', path, { ...options, data }),
  patch: (path, data = null, options = {}) => request('PATCH', path, { ...options, data }),
  delete: (path, options = {}) => request('DELETE', path, options),
  download,
}
