import axios, { type AxiosError, type InternalAxiosRequestConfig } from "axios";

const baseURL = import.meta.env.VITE_API_URL?.trim() || "";

export const api = axios.create({
  baseURL,
  headers: { "Content-Type": "application/json" }
});

const ACCESS = "vp_access";
const REFRESH = "vp_refresh";

export function getAccessToken() {
  return localStorage.getItem(ACCESS);
}

export function getRefreshToken() {
  return localStorage.getItem(REFRESH);
}

export function setTokens(access: string, refresh: string) {
  localStorage.setItem(ACCESS, access);
  localStorage.setItem(REFRESH, refresh);
}

export function clearTokens() {
  localStorage.removeItem(ACCESS);
  localStorage.removeItem(REFRESH);
}

api.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const t = getAccessToken();
  if (t) config.headers.Authorization = `Bearer ${t}`;
  return config;
});

let refreshing: Promise<string | null> | null = null;

async function refreshAccess(): Promise<string | null> {
  const rt = getRefreshToken();
  if (!rt) return null;
  const url = baseURL
    ? `${baseURL.replace(/\/$/, "")}/api/v1/auth/refresh`
    : "/api/v1/auth/refresh";
  const res = await axios.post(url, { refreshToken: rt });
  const data = res.data as { accessToken: string; refreshToken: string };
  setTokens(data.accessToken, data.refreshToken);
  return data.accessToken;
}

api.interceptors.response.use(
  (r) => r,
  async (error: AxiosError) => {
    const original = error.config as InternalAxiosRequestConfig & { _retry?: boolean };
    if (error.response?.status !== 401 || original._retry) return Promise.reject(error);
    original._retry = true;
    try {
      refreshing ??= refreshAccess().finally(() => {
        refreshing = null;
      });
      const newAccess = await refreshing;
      if (!newAccess) {
        clearTokens();
        return Promise.reject(error);
      }
      original.headers.Authorization = `Bearer ${newAccess}`;
      return api(original);
    } catch {
      clearTokens();
      return Promise.reject(error);
    }
  }
);
