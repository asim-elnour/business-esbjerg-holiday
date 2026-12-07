import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { api, getErrorMessage, isExpired } from "../api.ts";
import type { LoginRequest, UserResponse } from "../api/Api";

interface AuthContextValue {
  token: string | null;
  user: UserResponse | null;
  message: string;
  login: (request: LoginRequest) => Promise<void>;
  logout: (reason?: string) => void;
  expire: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  // bas el token bil sessionStorage ashan yidall baad el reload, wel state ashan React yirsom min jdid
  const [token, setToken] = useState<string | null>(() => sessionStorage.getItem("token"));
  const [user, setUser] = useState<UserResponse | null>(null);
  // lesh rjiet la safhet el login
  const [message, setMessage] = useState("");

  async function login(request: LoginRequest) {
    const response = await api.auth.authLogin(request);
    sessionStorage.setItem("token", response.token);
    setToken(response.token);
    setMessage("");
  }

  // el token byidall sahih la saa, bas el client binsah
  function logout(reason = "") {
    sessionStorage.removeItem("token");
    setToken(null);
    setUser(null);
    setMessage(reason);
  }

  function expire() {
    logout("Your session has expired. Please log in again.");
  }

  // meen inta w shu el role tabaak ashan el menu; token mayyit = login min jdid
  useEffect(() => {
    if (!token) return;

    api.auth
      .authMe()
      .then(setUser)
      .catch((error: unknown) => {
        if (isExpired(error)) expire();
        else logout(getErrorMessage(error));
      });
  }, [token]);

  return (
    <AuthContext.Provider value={{ token, user, message, login, logout, expire }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error("useAuth must be used inside an AuthProvider.");
  }

  return context;
}
