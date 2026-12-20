import { hideNativeSplash } from "@/bootstrap";
import { LoginScreen } from "@/features/authentication";

export default function LoginRoute() {
  return <LoginScreen onShown={hideNativeSplash} />;
}
