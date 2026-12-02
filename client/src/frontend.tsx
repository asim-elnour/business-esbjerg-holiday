import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter, RouterProvider } from "react-router";
import { MyHolidayPage } from "./pages/MyHolidayPage";
import "./index.css";

const router = createBrowserRouter([
  {
    path: "/",
    element: <MyHolidayPage />,
  },
]);

const elem = document.getElementById("root")!;
const app = (
  <StrictMode>
    <RouterProvider router={router} />
  </StrictMode>
);

// import.meta.hot bas mawjud fi bun dev
const root = import.meta.hot ? (import.meta.hot.data.root ??= createRoot(elem)) : createRoot(elem);

root.render(app);
