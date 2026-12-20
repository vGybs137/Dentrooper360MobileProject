import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useRouter, type Href } from "expo-router";
import { useEffect, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";

import { ThemedView, useInlineCollapse, useResolvedTheme } from "@/design-system";
import { isClinicSwitchEnabled } from "@/constants/multiClinicFlags";
import { queryKeys } from "@/constants/queryKeys";
import { loadClinicRegistry, type ClinicRegistryEntry } from "@/core/database";
import { rememberActiveClinicSession } from "@/core/session";
import { sameCustomerId } from "@/helpers/auth/customerId";
import {
  initialsFromPatientName,
  patientInitialsColorsFromName,
} from "@/helpers/patients/patientInitials";
import {
  mergeClinicSwitcherRows,
  switchClinicErrorMessage,
  useClinicsList,
  useSwitchClinicMutation,
} from "@/features/clinics";
import {
  useAuthUser,
  useClinicSwitchError,
  useClinicSwitchStore,
  useCustomerId,
  useIsSwitchingClinic,
} from "@/stores";
import type { ClinicMembership } from "@/core/session/types";

import { useRemoveClinicConfirmation } from "../hooks/useRemoveClinicConfirmation";
import { clinicFallbackLabel } from "../utils/clinicFallbackLabel";
import { clinicSwitcherPanelHeight } from "../utils/clinicSwitcherPanelHeight";
import type { ClinicLabelTranslate, ListedClinic } from "../utils/listedClinic.types";
import { listedClinicLabel } from "../utils/listedClinicLabel";
import { registryMembership } from "../utils/registryMembership";
import { AddClinicAccountOption } from "./AddClinicAccountOption";
import { ClinicSwitcherErrorText } from "./ClinicSwitcherErrorText";
import { ClinicSwitcherOption } from "./ClinicSwitcherOption";
import { ClinicSwitcherPanel } from "./ClinicSwitcherPanel";
import { RemoveClinicDialog } from "./RemoveClinicDialog";
import { SettingsProfileHeader } from "./SettingsProfileHeader";

/** Server memberships merged with locally paired registry clinics, excluding the active clinic. */
function buildSwitchableClinics(
  apiClinics: ClinicMembership[],
  registry: Record<string, ClinicRegistryEntry>,
  serverListLoaded: boolean,
  activeCustomerId: string | null,
  t: ClinicLabelTranslate,
): ListedClinic[] {
  const byId = new Map<string, ListedClinic>();
  const merged = mergeClinicSwitcherRows(
    apiClinics.map((clinic) => clinic.customerId),
    Object.keys(registry),
    serverListLoaded,
  );

  for (const row of merged) {
    if (row.fromServer) {
      const clinic = apiClinics.find((item) =>
        sameCustomerId(item.customerId, row.customerId),
      );
      if (!clinic) {
        continue;
      }
      const entry = Object.entries(registry).find(([customerId]) =>
        sameCustomerId(customerId, clinic.customerId),
      )?.[1];
      byId.set(clinic.customerId, {
        ...clinic,
        canMembershipSwitch: true,
        profileName: entry?.lastUserFullName ?? null,
      });
      continue;
    }

    const entry = registry[row.customerId];
    byId.set(row.customerId, registryMembership(row.customerId, entry, row.isActive));
  }

  return [...byId.values()]
    .filter((clinic) => !sameCustomerId(clinic.customerId, activeCustomerId))
    .sort((a, b) => listedClinicLabel(a, t).localeCompare(listedClinicLabel(b, t)));
}

export function SettingsProfileCard() {
  const { t } = useTranslation(["settings", "common"]);
  const router = useRouter();
  const queryClient = useQueryClient();
  const user = useAuthUser();
  const resolvedTheme = useResolvedTheme();
  const clinicSwitchEnabled = isClinicSwitchEnabled();
  const activeCustomerId = useCustomerId();
  const clinicsQuery = useClinicsList();
  const registryQuery = useQuery({
    queryKey: queryKeys.auth.clinicRegistry,
    queryFn: loadClinicRegistry,
    enabled: clinicSwitchEnabled,
  });
  const switchMutation = useSwitchClinicMutation();
  const removal = useRemoveClinicConfirmation();
  const isSwitching = useIsSwitchingClinic();
  const switchStoreError = useClinicSwitchError();
  const clearSwitchError = useClinicSwitchStore((state) => state.clearError);
  const [expanded, setExpanded] = useState(false);

  const displayName = user?.fullName?.trim() || t("settings:profile.signedIn");
  const activeClinicLabel = useMemo(() => {
    if (!activeCustomerId) {
      return null;
    }
    const membership = (clinicsQuery.data?.clinics ?? []).find((clinic) =>
      sameCustomerId(clinic.customerId, activeCustomerId),
    );
    return clinicFallbackLabel(
      {
        customerId: activeCustomerId,
        clinicDisplayName: membership?.clinicDisplayName ?? null,
      },
      t,
    );
  }, [activeCustomerId, clinicsQuery.data?.clinics, t]);
  const initials = useMemo(
    () => initialsFromPatientName(displayName),
    [displayName],
  );
  const initialsColors = useMemo(
    () =>
      patientInitialsColorsFromName(displayName, {
        isDark: resolvedTheme === "dark",
      }),
    [displayName, resolvedTheme],
  );

  useEffect(() => {
    if (!activeCustomerId || !user) {
      return;
    }
    void (async () => {
      await rememberActiveClinicSession(activeCustomerId, {
        fullName: user.fullName,
        email: user.email,
      });
      await queryClient.invalidateQueries({
        queryKey: queryKeys.auth.clinicRegistry,
      });
    })();
  }, [activeCustomerId, queryClient, user]);

  const otherClinics = useMemo(
    () =>
      buildSwitchableClinics(
        clinicsQuery.data?.clinics ?? [],
        registryQuery.data?.clinics ?? {},
        clinicsQuery.isSuccess,
        activeCustomerId,
        t,
      ),
    [
      activeCustomerId,
      clinicsQuery.data?.clinics,
      clinicsQuery.isSuccess,
      registryQuery.data?.clinics,
      t,
    ],
  );

  const rowCount = otherClinics.length + 1; // clinics + "Add account"
  const { containerStyle, chevronStyle, mounted } = useInlineCollapse(
    expanded && clinicSwitchEnabled,
    clinicSwitcherPanelHeight(rowCount),
  );

  const busy = isSwitching || switchMutation.isPending || removal.isRemoving;
  const switchError =
    switchStoreError ??
    (switchMutation.isError
      ? switchClinicErrorMessage(switchMutation.error)
      : undefined);
  function requestClinic(clinic: ListedClinic) {
    if (busy || !clinic.isActive) {
      return;
    }

    switchMutation.reset();
    clearSwitchError();
    setExpanded(false);
    switchMutation.mutate(clinic.customerId);
  }

  function handleAddAccount() {
    setExpanded(false);
    void queryClient.invalidateQueries({
      queryKey: queryKeys.auth.clinicRegistry,
    });
    router.push({
      pathname: "/(auth)/qr-scanner",
      params: { mode: "add" },
    } as Href);
  }

  function toggleSwitcher() {
    if (!expanded) {
      void queryClient.invalidateQueries({
        queryKey: queryKeys.auth.clinicRegistry,
      });
      void clinicsQuery.refetch();
    }
    setExpanded((current) => !current);
  }

  return (
    <>
      <ThemedView
        className="overflow-hidden"
        inset="none"
        surface="sunken"
        variant="card"
      >
        <SettingsProfileHeader
          chevronStyle={chevronStyle}
          clinicLabel={activeClinicLabel}
          displayName={displayName}
          expanded={expanded}
          initials={initials}
          initialsColors={initialsColors}
          onToggle={toggleSwitcher}
          switchable={clinicSwitchEnabled}
        />

        {clinicSwitchEnabled && mounted ? (
          <ClinicSwitcherPanel containerStyle={containerStyle} expanded={expanded}>
            {otherClinics.map((clinic) => {
              const label = listedClinicLabel(clinic, t);
              return (
                <ClinicSwitcherOption
                  busy={busy}
                  canSelect={clinic.isActive && !busy}
                  clinicName={clinicFallbackLabel(clinic, t)}
                  initials={initialsFromPatientName(label)}
                  initialsColors={patientInitialsColorsFromName(label, {
                    isDark: resolvedTheme === "dark",
                  })}
                  key={clinic.customerId}
                  label={label}
                  onRemove={() => removal.requestRemove(clinic)}
                  onSelect={() => requestClinic(clinic)}
                />
              );
            })}
            <AddClinicAccountOption disabled={busy} onPress={handleAddAccount} />
          </ClinicSwitcherPanel>
        ) : null}

        {switchError || removal.removeError ? (
          <ClinicSwitcherErrorText message={switchError ?? removal.removeError ?? ""} />
        ) : null}
      </ThemedView>
      <RemoveClinicDialog
        clinicLabel={removal.removeTarget ? clinicFallbackLabel(removal.removeTarget, t) : null}
        onCancel={removal.cancelRemove}
        onConfirm={removal.confirmRemove}
        removing={removal.isRemoving}
        visible={removal.removeTarget != null}
      />
    </>
  );
}

