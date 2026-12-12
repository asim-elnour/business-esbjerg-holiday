import { useState, type FormEvent } from "react";
import { getErrorMessage } from "../api.ts";
import { useAuth } from "../auth/AuthProvider";
import icon from "../icon.svg";

export function LoginPage() {
  const { login, message } = useAuth();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  // iza el token khilis, el AuthProvider biqul lesh
  const [error, setError] = useState(message);
  const [isLoading, setIsLoading] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");
    setIsLoading(true);

    try {
      await login({ email, password });
    } catch (error) {
      setError(getErrorMessage(error));
    } finally {
      // el zirr byirja dayman, nijeh el login aw la
      setIsLoading(false);
    }
  }

  // bala menu: el esm w el form bil nuss, w el footer taht
  return (
    <div className="login">
      {/* main badal div, ashan el screen reader yilaqi el mohtawa dughri */}
      <main className="login-main">
        <div className="brand">
          <img src={icon} alt="" />
          <span>Business Esbjerg Holiday</span>
        </div>
        <h1>Log in</h1>

        <form className="user-form" onSubmit={handleSubmit}>
          <label htmlFor="email">Email</label>
          <input
            id="email"
            type="email"
            autoComplete="username"
            value={email}
            onChange={event => setEmail(event.target.value)}
            required
          />

          <label htmlFor="password">Password</label>
          <input
            id="password"
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={event => setPassword(event.target.value)}
            required
          />

          {error && <p className="error">{error}</p>}

          <button type="submit" disabled={isLoading}>
            {isLoading ? "Logging in..." : "Log in"}
          </button>
        </form>
      </main>

      <footer>© 2026 Business Esbjerg</footer>
    </div>
  );
}
