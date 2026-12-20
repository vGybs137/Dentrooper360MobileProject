/**
 * Public authentication feature surface: sign-in screen, login form, splash
 * intro motion and the auth flow state shared with onboarding.
 */

export { AuthFlowSplashBridge } from "./components/AuthFlowSplashBridge";
export { LoginForm } from "./components/LoginForm";
export { SplashIntroLayout } from "./components/SplashIntroLayout";
export {
  useAuthSlideTiming,
  useSlideFromRightStyle,
  useSlideFromRightToLeftStyle,
} from "./hooks/useAuthMotion";
export { useLoginLogoRestLayout } from "./hooks/useAuthLogoRestOffset";
export { LoginScreen } from "./screens/LoginScreen";
export {
  loginWorkflowBinding,
  type LoginWorkflowPort,
} from "./services/loginWorkflowBinding";
export {
  useAuthFlowIsLeaving,
  useAuthFlowSplashIntro,
  useBeginOnboardingExit,
  useRestoreOnboarding,
} from "./state/authFlowStore";
