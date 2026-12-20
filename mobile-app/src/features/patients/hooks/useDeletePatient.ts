import { useCallback, useState } from "react";
import { useTranslation } from "react-i18next";

import { requestSync } from "@/core/sync";
import type { FeedbackOverlayProps } from "@/design-system";

import { deletePatientAndRelated } from "../services/deletePatient";
import { patientDeleteFeedback } from "../utils/patientDeleteFeedback";
import type { PatientDetailsData } from "./usePatientDetails";

/** Delete confirmation, progress feedback and navigation for the patient details screen. */
export function useDeletePatient(patient: PatientDetailsData | null, onDeleted: () => void) {
  const { t } = useTranslation(["patients", "common", "errors"]);
  const [deleteVisible, setDeleteVisible] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const [deleteFeedback, setDeleteFeedback] = useState<FeedbackOverlayProps | null>(null);

  const dismissDeleteFeedback = useCallback(() => {
    setDeleteFeedback(null);
    setIsDeleting(false);
  }, []);

  const requestDelete = useCallback(() => {
    if (!patient) {
      return;
    }
    setDeleteVisible(true);
  }, [patient]);

  const cancelDelete = useCallback(() => {
    if (isDeleting) {
      return;
    }
    setDeleteVisible(false);
  }, [isDeleting]);

  const confirmDelete = useCallback(() => {
    if (!patient || isDeleting) {
      return;
    }

    setIsDeleting(true);
    setDeleteVisible(false);
    setDeleteFeedback(patientDeleteFeedback({ stage: "loading" }, t));

    void (async () => {
      try {
        await deletePatientAndRelated(patient.id);
        requestSync();
        const onDone = () => {
          setDeleteFeedback(null);
          onDeleted();
        };
        setDeleteFeedback(patientDeleteFeedback({ stage: "success", onDone }, t));
      } catch (error) {
        setIsDeleting(false);
        setDeleteFeedback(
          patientDeleteFeedback({ stage: "error", error, onDismiss: dismissDeleteFeedback }, t),
        );
      }
    })();
  }, [dismissDeleteFeedback, isDeleting, onDeleted, patient, t]);

  return { deleteVisible, isDeleting, deleteFeedback, requestDelete, cancelDelete, confirmDelete };
}
