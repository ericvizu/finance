import { RouterProvider } from "react-router";
import { router } from "./app/router";
import { AuthProvider } from "./lib/auth/AuthProvider";

export default function App() {
  return (
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  );
}
