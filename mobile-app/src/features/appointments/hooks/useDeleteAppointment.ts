import { useDatabase } from "@nozbe/watermelondb/react";
import { useCallback, useState } from "react";
import { useTranslation } from "react-i18next";

import type { FeedbackOverlayProps } from "@/design-system";

import { deleteAppointment } from "../services/deleteAppointment";
import { appointmentDeleteFeedback } from "../utils/appointmentDeleteFeedback";
import type { AppointmentDetails } from "./useAppointmentDetails";

/** Delete confirmation, progress feedback and navigation for the appointment details screen. */
export function useDeleteAppointment(details: AppointmentDetails | null, onDeleted: () => void) {
  const { t } = useTranslation(["schedule", "common", "errors", "a11y"]);
  const database = useDatabase();
  const [deleteVisible, setDeleteVisible] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const [deleteFeedback, setDeleteFeedback] = useState<FeedbackOverlayProps | null>(null);

  const dismissDeleteFeedback = useCallback(() => {
    setDeleteFeedback(null);
    setIsDeleting(false);
  }, []);

  const requestDelete = useCallback(() => {
    if (!details) {
      return;
    }
    setDeleteVisible(true);
  }, [details]);

  const cancelDelete = useCallback(() => {
    if (isDeleting) {
      return;
    }
    setDeleteVisible(false);
  }, [isDeleting]);

  const confirmDelete = useCallback(() => {
    if (!details || isDeleting) {
      return;
    }

    const appointment = details.appointment;
    setIsDeleting(true);
    setDeleteVisible(false);
    setDeleteFeedback(appointmentDeleteFeedback({ stage: "loading" }, t));

    void (async () => {
      try {
        await deleteAppointment(database, appointment);
        const onDone = () => {
          setDeleteFeedback(null);
          onDeleted();
        };
        setDeleteFeedback(appointmentDeleteFeedback({ stage: "success", onDone }, t));
      } catch (error) {
        setIsDeleting(false);
        setDeleteFeedback(
          appointmentDeleteFeedback({ stage: "error", error, onDismiss: dismissDeleteFeedback }, t),
        );
      }
    })();
  }, [database, details, dismissDeleteFeedback, isDeleting, onDeleted, t]);

  return { deleteVisible, isDeleting, deleteFeedback, requestDelete, cancelDelete, confirmDelete };
}
