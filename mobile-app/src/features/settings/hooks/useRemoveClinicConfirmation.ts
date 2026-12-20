import { useState } from "react";

import { removeClinicErrorMessage, useRemoveClinicMutation } from "@/features/clinics";

import type { ListedClinic } from "../utils/listedClinic.types";

/** Confirmation state around the clinics feature's remove-clinic mutation. */
export function useRemoveClinicConfirmation() {
  const removeMutation = useRemoveClinicMutation();
  const [removeTarget, setRemoveTarget] = useState<ListedClinic | null>(null);

  function requestRemove(clinic: ListedClinic) {
    removeMutation.reset();
    setRemoveTarget(clinic);
  }

  function cancelRemove() {
    if (removeMutation.isPending) {
      return;
    }
    setRemoveTarget(null);
  }

  function confirmRemove() {
    if (!removeTarget) {
      return;
    }
    removeMutation.mutate(removeTarget.customerId, {
      onSuccess: () => {
        setRemoveTarget(null);
      },
    });
  }

  return {
    removeTarget,
    isRemoving: removeMutation.isPending,
    removeError: removeMutation.isError
      ? removeClinicErrorMessage(removeMutation.error)
      : undefined,
    requestRemove,
    cancelRemove,
    confirmRemove,
  };
}
