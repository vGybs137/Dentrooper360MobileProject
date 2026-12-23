import { Modal, View } from "react-native";

import { FeedbackOverlay, type FeedbackOverlayProps } from "./FeedbackOverlay";

/** Full-screen modal host for a feedback overlay; renders nothing when `feedback` is null. */
export function FeedbackOverlayModal({ feedback }: { feedback: FeedbackOverlayProps | null }) {
  if (!feedback) {
    return null;
  }

  return (
    <Modal animationType="fade" statusBarTranslucent transparent visible>
      <View className="flex-1">
        <FeedbackOverlay {...feedback} />
      </View>
    </Modal>
  );
}
