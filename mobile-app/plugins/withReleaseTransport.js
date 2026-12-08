const {
  AndroidConfig,
  withAndroidManifest,
  withDangerousMod,
  withInfoPlist,
} = require("@expo/config-plugins");
const fs = require("fs");
const path = require("path");

/**
 * Release and preview binaries disallow cleartext. debug-overrides still
 * permit HTTP on a debuggable local build (Metro and a LAN API).
 * The EAS "development" profile is often a non-debuggable dev client, so
 * it must allow cleartext or it cannot reach Metro.
 */
const CLEARTEXT_RELEASE = `<?xml version="1.0" encoding="utf-8"?>
<network-security-config>
    <base-config cleartextTrafficPermitted="false" />
    <debug-overrides>
        <base-config cleartextTrafficPermitted="true" />
    </debug-overrides>
</network-security-config>
`;

const CLEARTEXT_DEVELOPMENT = `<?xml version="1.0" encoding="utf-8"?>
<network-security-config>
    <base-config cleartextTrafficPermitted="true" />
</network-security-config>
`;

function isEasDevelopmentProfile() {
  return process.env.EAS_BUILD_PROFILE === "development";
}

function isReleaseDistributionProfile() {
  const profile = process.env.EAS_BUILD_PROFILE;
  return Boolean(profile) && profile !== "development";
}

function withReleaseTransport(config) {
  const permitCleartext = isEasDevelopmentProfile();

  config = withDangerousMod(config, [
    "android",
    async (modConfig) => {
      const xmlDir = path.join(
        modConfig.modRequest.platformProjectRoot,
        "app/src/main/res/xml",
      );
      fs.mkdirSync(xmlDir, { recursive: true });
      fs.writeFileSync(
        path.join(xmlDir, "network_security_config.xml"),
        permitCleartext ? CLEARTEXT_DEVELOPMENT : CLEARTEXT_RELEASE,
      );
      return modConfig;
    },
  ]);

  config = withAndroidManifest(config, (modConfig) => {
    const application = AndroidConfig.Manifest.getMainApplicationOrThrow(
      modConfig.modResults,
    );
    application.$["android:usesCleartextTraffic"] = permitCleartext
      ? "true"
      : "false";
    application.$["android:networkSecurityConfig"] =
      "@xml/network_security_config";
    return modConfig;
  });

  config = withInfoPlist(config, (modConfig) => {
    if (!isReleaseDistributionProfile()) {
      return modConfig;
    }

    const ats = modConfig.modResults.NSAppTransportSecurity;
    if (!ats || typeof ats !== "object") {
      return modConfig;
    }

    delete ats.NSAllowsArbitraryLoads;
    delete ats.NSAllowsArbitraryLoadsForMedia;
    delete ats.NSAllowsArbitraryLoadsInWebContent;
    delete ats.NSAllowsLocalNetworking;
    if (Object.keys(ats).length === 0) {
      delete modConfig.modResults.NSAppTransportSecurity;
    }

    return modConfig;
  });

  return config;
}

module.exports = withReleaseTransport;
