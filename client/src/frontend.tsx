import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter, RouterProvider } from "react-router";
import { AuthProvider } from "./auth/AuthProvider";
import { Layout } from "./Layout";
import { BalancesPage } from "./pages/BalancesPage";
import { CalendarPage } from "./pages/CalendarPage";
import { DaysOffPage } from "./pages/DaysOffPage";
import { MyHolidayPage } from "./pages/MyHolidayPage";
import { RequestsPage } from "./pages/RequestsPage";
import { RulesPage } from "./pages/RulesPage";
import { UsersPage } from "./pages/UsersPage";
import "./index.css";

// el Layout fih el login wel menu, w el safha btitrsam makan el <Outlet />
const router = createBrowserRouter([
  {
    path: "/",
    element: <Layout />,
    children: [
      { index: true, element: <MyHolidayPage /> },
      { path: "requests", element: <RequestsPage /> },
      { path: "balances", element: <BalancesPage /> },
      { path: "users", element: <UsersPage /> },
      { path: "calendar", element: <CalendarPage /> },
      { path: "rules", element: <RulesPage /> },
      { path: "days-off", element: <DaysOffPage /> },
      // ay path tani, hatta safha qadime mitl /settings: el Layout byiwaddi la awwal safha bil menu
      { path: "*" },
    ],
  },
]);

const elem = document.getElementById("root")!;
const app = (
  <StrictMode>
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  </StrictMode>
);

// import.meta.hot bas mawjud fi bun dev
const root = import.meta.hot ? (import.meta.hot.data.root ??= createRoot(elem)) : createRoot(elem);

root.render(app);
