import React, { createContext, useContext, useEffect, useState } from 'react'

/**
 * Auth Context
 */
const AuthContext = createContext(null)

/**
 * Base API
 */
const API_URL = import.meta.env.VITE_API_URL ?? '/api/v1'
const TOKEN_KEY = 'token'

/**
 * Utilities
 */
function urlJoin(base, path) {
  if (!path) return base
  return base.replace(/\/+$/,'') + '/' + String(path).replace(/^\/+/,'')
}

function parseJwt(token) {
  try {
    const base64Url = token.split('.')[1]
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/')
    const jsonPayload = decodeURIComponent(
      atob(base64).split('')
        .map(c => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    )
    return JSON.parse(jsonPayload)
  } catch {
    return null
  }
}

function extractUserFromPayload(payload) {
  if (!payload) return null

  const sub =
    payload.sub ||
    payload.nameid ||
    payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ||
    payload['http://schemas.microsoft.com/identity/claims/objectidentifier'] ||
    null

  const email =
    payload.email ||
    payload.upn ||
    payload.unique_name ||
    payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] ||
    null

  let role =
    payload.role ||
    payload.roles ||
    payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ||
    null

  if (Array.isArray(role)) role = role[0] ?? null

  if (!sub && !email) return null
  return { sub, email, role }
}

/**
 * Provider
 */
export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [token, setToken] = useState(null)

  // Reidrata token do localStorage
  useEffect(() => {
    const t = localStorage.getItem(TOKEN_KEY)
    if (!t) return

    const payload = parseJwt(t)
    const u = extractUserFromPayload(payload)

    if (!u || (payload?.exp && payload.exp * 1000 <= Date.now())) {
      localStorage.removeItem(TOKEN_KEY)
      return
    }
    setToken(t)
    setUser(u)
  }, [])

  async function login(email, password) {
    const r = await fetch(urlJoin(API_URL, '/auth/login'), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password })
    })

    if (!r.ok) {
      const e = await r.json().catch(() => ({}))
      throw new Error(e.title || e.detail || 'Login failed')
    }

    const data = await r.json()

    const rawToken = data.Token || data.token || data.accessToken || data.jwt
    if (!rawToken || typeof rawToken !== 'string') {
      throw new Error('Token was not receive.')
    }

    const incomingUser = data.User || data.user || null
    const parsedUser = incomingUser ?? extractUserFromPayload(parseJwt(rawToken))

    if (!parsedUser) {
      throw new Error('Invalid Token.')
    }

    localStorage.setItem(TOKEN_KEY, rawToken)
    setToken(rawToken)
    setUser(parsedUser)
  }

  function logout() {
    localStorage.removeItem(TOKEN_KEY)
    setUser(null)
    setToken(null)
  }


  async function api(path, opts = {}) {
  const headers = new Headers(opts.headers || {});
  if (token) headers.set('Authorization', `Bearer ${token}`);

  let body = opts.body;

  if (body instanceof FormData || body instanceof Blob) {

  } else if (body && typeof body === 'object') {
    if (!headers.has('Content-Type')) headers.set('Content-Type', 'application/json');
    body = JSON.stringify(body);
  }

  if (!headers.has('Accept')) headers.set('Accept', 'application/json');

  const res = await fetch(urlJoin(API_URL, path), {
    ...opts,
    headers,
    body,
  });

  if (res.status === 401) {
    logout();
    throw new Error('Expired. Do the Login again.');
  }
  if (res.status === 429) {
    throw new Error('Too much request. Wait a moment');
  }

  if (!res.ok) {
    const text = await res.text();
    try {
      const pb = text ? JSON.parse(text) : null;
      throw new Error(pb?.title || pb?.detail || `${res.status} ${res.statusText}`);
    } catch {
      throw new Error(text || `${res.status} ${res.statusText}`);
    }
  }

  return res;
}

  return (
    <AuthContext.Provider value={{ user, token, login, logout, api }}>
      {children}
    </AuthContext.Provider>
  )
}

/** Hook */
export const useAuth = () => useContext(AuthContext)
