import { Outlet, useLocation, useNavigate } from "react-router";
import { useAuth } from "./auth/AuthProvider";
import { LoginPage } from "./pages/LoginPage";

// kol safha bil menu w meen bishufha; el server kaman byifhas kol talab
const pages = [
  { path: "/", label: "My holiday", roles: ["employee"] },
  { path: "/calendar", label: "Calendar", roles: ["employee", "accountant", "owner"] },
  { path: "/requests", label: "Requests", roles: ["accountant"] },
  { path: "/users", label: "Users", roles: ["accountant", "owner"] },
  { path: "/settings", label: "Settings", roles: ["owner"] },
];

export function Layout() {
  const { token, user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  // bala login, safhet el login makan ay safha, w baad el login btirja nafs el safha
  if (!token) return <LoginPage />;
  if (!user) {
    return (
      <div className="app">
        <p>Loading...</p>
      </div>
    );
  }

  const links = pages.filter(page => page.roles.includes(user.role));

  return (
    <div className="app">
      <nav>
        {links.map(link => (
          <button key={link.path} onClick={() => navigate(link.path)}>
            {link.label}
          </button>
        ))}
        <span>
          Logged in as <strong>{user.name}</strong> ({user.role})
        </span>
        <button onClick={() => logout()}>Log out</button>
      </nav>

      {/* bas el safhat elli bil menu tabaak */}
      {links.some(link => link.path === location.pathname) && <Outlet />}
    </div>
  );
}
