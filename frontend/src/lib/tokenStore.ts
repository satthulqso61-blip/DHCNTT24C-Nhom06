// Giữ Access Token hoàn toàn trong bộ nhớ (tránh XSS đọc từ localStorage).
// Refresh Token được Backend quản lý qua HttpOnly cookie (SameSite=Strict).
type SessionClearedListener = () => void;

let inMemoryAccessToken: string | null = null;
const listeners = new Set<SessionClearedListener>();

export const tokenStore = {
  getAccessToken(): string | null {
    return inMemoryAccessToken;
  },

  setAccessToken(token: string | null): void {
    inMemoryAccessToken = token;
  },

  subscribeSessionCleared(listener: SessionClearedListener): () => void {
    listeners.add(listener);
    return () => {
      listeners.delete(listener);
    };
  },

  notifySessionCleared(): void {
    inMemoryAccessToken = null;
    listeners.forEach((listener) => listener());
  },
};
