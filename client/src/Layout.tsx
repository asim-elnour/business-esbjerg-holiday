import { Fragment } from "react";
import { Navigate, Outlet, useLocation, useNavigate } from "react-router";
import { roles, showDay } from "./api.ts";
import { useAuth } from "./auth/AuthProvider";
import icon from "./icon.svg";
import { LoginPage } from "./pages/LoginPage";

// kol safha bil menu w meen bishufha, bi hadha el tartib; el server kaman byifhas kol talab
const pages = [
  { path: "/", label: "My holiday", roles: ["employee"] },
  { path: "/requests", label: "Requests", roles: ["accountant"] },
  { path: "/balances", label: "Balances", roles: ["accountant"] },
  { path: "/users", label: "Users", roles: ["accountant", "owner"] },
  { path: "/calendar", label: "Calendar", roles: ["employee", "accountant", "owner"] },
  { path: "/rules", label: "Holiday rules", roles: ["owner"], group: "Settings" },
  { path: "/days-off", label: "Days off", roles: ["owner"], group: "Settings" },
];

// "System owner" btsir "SO" bil dayra
function initials(name: string) {
  return name
    .split(" ")
    .map(word => word.charAt(0))
    .join("")
    .slice(0, 2)
    .toUpperCase();
}

export function Layout() {
  const { token, user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  // bala login, safhet el login makan ay safha
  if (!token) return <LoginPage />;
  if (!user) {
    return (
      <div className="login">
        <div className="login-main">
          <p className="hint">Loading...</p>
        </div>
      </div>
    );
  }

  const links = pages.filter(page => page.roles.includes(user.role));

  // baad el login, aw safha mish elak: awwal safha bil menu tabaak
  const current = links.find(link => link.path === location.pathname);
  if (!current && links[0]) return <Navigate to={links[0].path} replace />;

  return (
    <div className="shell">
      <aside className="side">
        <div className="brand">
          <img src={icon} alt="" />
          <span>Business Esbjerg Holiday</span>
        </div>

        <nav>
          {links.map((link, index) => (
            <Fragment key={link.path}>
              {/* esm el majmua marra wahde, foq awwal safha fiha */}
              {link.group && link.group !== links[index - 1]?.group && <p className="group">{link.group}</p>}
              <button
                aria-current={link.path === location.pathname ? "page" : undefined}
                onClick={() => navigate(link.path)}
              >
                {link.label}
              </button>
            </Fragment>
          ))}
        </nav>

        {/* meen fatih, taht el menu */}
        <div className="account">
          <span className="avatar" aria-hidden="true">
            {initials(user.name)}
          </span>
          <div className="who">
            <strong>{user.name}</strong>
            <small>{user.email}</small>
          </div>
          {/* el ijaza btinhasab min awwal yom, fa mnfarji min imta */}
          <p className="role">
            Role: {roles[user.role] ?? user.role}
            <br />
            Since: {showDay(user.firstDay)}
          </p>
          <button onClick={() => logout()}>Log out</button>
        </div>
      </aside>

      {/* el safha btirsom foqha w nussha hon, w el footer dayman taht */}
      <main>
        {/* bas el safhat elli bil menu tabaak */}
        {current && <Outlet />}
        <footer>© 2026 Business Esbjerg</footer>
      </main>
    </div>
  );
}
