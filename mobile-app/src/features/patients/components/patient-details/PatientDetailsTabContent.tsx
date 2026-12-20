import type { ComponentProps } from "react";
import { ScrollView } from "react-native";

import { semantic } from "@/design-system";

import { PatientAppointmentsTab } from "./PatientAppointmentsTab";
import type { PatientDetailsTab } from "./PatientDetailsTabs";
import { PatientOverviewTab } from "./PatientOverviewTab";
import { PatientPaymentsTab } from "./PatientPaymentsTab";
import { PatientServicesTab } from "./PatientServicesTab";

type PatientDetailsTabContentProps = {
  activeTab: PatientDetailsTab;
  overview: ComponentProps<typeof PatientOverviewTab>;
  appointments: ComponentProps<typeof PatientAppointmentsTab>;
  services: ComponentProps<typeof PatientServicesTab>;
  payments: ComponentProps<typeof PatientPaymentsTab>;
};

export function PatientDetailsTabContent({
  activeTab,
  overview,
  appointments,
  services,
  payments,
}: PatientDetailsTabContentProps) {
  switch (activeTab) {
    case "overview":
      return (
        <ScrollView
          className="flex-1"
          contentContainerStyle={{
            paddingBottom: semantic.space.page,
          }}
          showsVerticalScrollIndicator={false}
        >
          <PatientOverviewTab {...overview} />
        </ScrollView>
      );
    case "appointments":
      return <PatientAppointmentsTab {...appointments} />;
    case "services":
      return <PatientServicesTab {...services} />;
    case "payments":
      return <PatientPaymentsTab {...payments} />;
    default:
      return null;
  }
}
