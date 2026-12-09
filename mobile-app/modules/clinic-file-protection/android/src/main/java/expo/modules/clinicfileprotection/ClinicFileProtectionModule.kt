package expo.modules.clinicfileprotection

import expo.modules.kotlin.modules.Module
import expo.modules.kotlin.modules.ModuleDefinition

class ClinicFileProtectionModule : Module() {
  override fun definition() = ModuleDefinition {
    Name("ClinicFileProtection")

    // Android backup exclusion is the manifest data-extraction rules.
    Function("excludeFromBackup") { _: String ->
      true
    }
  }
}
