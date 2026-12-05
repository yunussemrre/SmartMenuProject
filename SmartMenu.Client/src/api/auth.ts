import axios from 'axios';
import type { User } from '../types';

const TOKEN_KEY = 'authToken';
const USER_KEY = 'loggedUser';

export interface LoginResponse {
  token: string;
  expiresAt: string;
  user: User;
}

export const getToken = (): string | null => localStorage.getItem(TOKEN_KEY);

/** Kayıtlı kullanıcıyı döner; token yoksa (eski oturum vb.) null döner. */
export const getStoredUser = (): User | null => {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw || !getToken()) return null;
  try {
    return JSON.parse(raw) as User;
  } catch {
    return null;
  }
};

export const saveAuth = (data: LoginResponse) => {
  localStorage.setItem(TOKEN_KEY, data.token);
  localStorage.setItem(USER_KEY, JSON.stringify(data.user));
};

export const clearAuth = () => {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
};

// Her isteğe token'ı otomatik ekle
axios.interceptors.request.use((config) => {
  const token = getToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// Token süresi dolduysa veya geçersizse oturumu kapatıp giriş ekranına yönlendir
axios.interceptors.response.use(
  (response) => response,
  (error) => {
    const status = error?.response?.status;
    const url: string = error?.config?.url ?? '';
    if (status === 401 && getToken() && !url.includes('/Auth/login')) {
      clearAuth();
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);
