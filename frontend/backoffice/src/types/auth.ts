export interface AuthContextType {
  username: string | null;
  sessionId: string | null;
  isAuthenticated: boolean;
  login: (username: string, sessionId: string) => void;
  logout: () => void;
}
