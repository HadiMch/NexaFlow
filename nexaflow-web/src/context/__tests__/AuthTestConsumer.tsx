import { useAuth } from "../AuthContext";

export default function AuthTestConsumer() {
  const { status, user, login, logout, refreshSession } = useAuth();

  return (
    <div>
      <p data-testid="auth-status">{status}</p>

      <p data-testid="auth-email">{user?.email ?? "none"}</p>

      <button
        onClick={() =>
          void login({
            email: "test@example.com",
            password: "ValidPassword!2026",
          })
        }
      >
        Login
      </button>

      <button onClick={() => void logout()}>Logout</button>

      <button onClick={() => void refreshSession()}>Refresh session</button>
    </div>
  );
}
