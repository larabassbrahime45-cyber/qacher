import { Login } from "./components/Login";
import { Shell } from "./components/Shell";
import { StoreProvider, useStore } from "./lib/store";

function Root() {
  const { session } = useStore();
  return session ? <Shell /> : <Login />;
}

export default function App() {
  return (
    <StoreProvider>
      <Root />
    </StoreProvider>
  );
}
