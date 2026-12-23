/**
 * Public authentication feature surface: sign-in screen, login form, splash
 * intro motion and the auth flow state shared with onboarding.
 */

export { AuthFlowSplashBridge } from "./components/AuthFlowSplashBridge";
export { LoginForm } from "./components/LoginForm";
export { SplashIntroLayout } from "./components/SplashIntroLayout";
export { useAuthSlideTiming } from "./hooks/useAuthSlideTiming";
export { useLoginLogoRestLayout } from "./hooks/useLoginLogoRestLayout";
export { useSlideFromRightStyle } from "./hooks/useSlideFromRightStyle";
export { useSlideFromRightToLeftStyle } from "./hooks/useSlideFromRightToLeftStyle";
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
