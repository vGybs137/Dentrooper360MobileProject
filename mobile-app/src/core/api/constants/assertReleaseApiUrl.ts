import { PRODUCTION_API_URL } from "./apiBaseUrl.constants";
import { ReleaseApiUrlError } from "./ReleaseApiUrlError";

const DEVELOPMENT_HOST_SUFFIXES = [
  ".local",
  ".localhost",
  ".localdomain",
  ".ngrok.io",
  ".ngrok.app",
  ".ngrok.dev",
  ".ngrok-free.app",
  ".ngrok-free.dev",
  ".loca.lt",
  ".localtunnel.me",
  ".trycloudflare.com",
  ".cfargotunnel.com",
  ".exp.direct",
  ".exp.host",
];

function normalizeHostname(hostname: string): string {
  let host = hostname.toLowerCase();
  if (host.startsWith("[") && host.endsWith("]")) {
    host = host.slice(1, -1);
  }
  if (host.endsWith(".")) {
    host = host.slice(0, -1);
  }
  return host;
}

function parseIpv4(host: string): number[] | null {
  const parts = host.split(".");
  if (parts.length !== 4 || parts.some((part) => !/^\d{1,3}$/.test(part))) {
    return null;
  }

  const octets = parts.map((part) => Number(part));
  if (octets.some((octet) => octet > 255)) {
    return null;
  }

  return octets;
}

/** IPv4 embedded in a canonical `::ffff:hhhh:hhhh` hostname. */
function parseMappedIpv4(host: string): number[] | null {
  const match = /^::ffff:([0-9a-f]{1,4}):([0-9a-f]{1,4})$/.exec(host);
  if (!match) {
    return null;
  }

  const high = Number.parseInt(match[1], 16);
  const low = Number.parseInt(match[2], 16);
  return [(high >> 8) & 0xff, high & 0xff, (low >> 8) & 0xff, low & 0xff];
}

function isPublicIpv4(octets: number[]): boolean {
  const [a, b, c] = octets;
  if (a === 0 || a === 10 || a === 127) {
    return false;
  }
  if (a === 100 && b >= 64 && b <= 127) {
    return false;
  }
  if (a === 169 && b === 254) {
    return false;
  }
  if (a === 172 && b >= 16 && b <= 31) {
    return false;
  }
  if (a === 192 && b === 0 && (c === 0 || c === 2)) {
    return false;
  }
  if (a === 192 && b === 168) {
    return false;
  }
  if (a === 198 && (b === 18 || b === 19)) {
    return false;
  }
  if (a === 198 && b === 51 && c === 100) {
    return false;
  }
  if (a === 203 && b === 0 && c === 113) {
    return false;
  }
  if (a >= 224) {
    return false;
  }

  return true;
}

/** Global unicast is 2000::/3, excluding the documentation prefix. */
function isGlobalUnicastIpv6(host: string): boolean {
  if (host === "2001:db8" || host.startsWith("2001:db8:")) {
    return false;
  }

  const first = host.split(":")[0];
  if (!first) {
    return false;
  }

  const value = Number.parseInt(first, 16);
  return Number.isInteger(value) && value >= 0x2000 && value <= 0x3fff;
}

function isDevelopmentHost(hostname: string): boolean {
  const host = normalizeHostname(hostname);
  if (!host || host === "localhost" || host === "localdomain") {
    return true;
  }

  if (
    DEVELOPMENT_HOST_SUFFIXES.some(
      (suffix) => host === suffix.slice(1) || host.endsWith(suffix),
    )
  ) {
    return true;
  }

  if (/^\d{1,3}(\.\d{1,3}){3}$/.test(host)) {
    const octets = parseIpv4(host);
    return !octets || !isPublicIpv4(octets);
  }

  if (host.includes(":")) {
    const mapped = parseMappedIpv4(host);
    if (mapped) {
      return !isPublicIpv4(mapped);
    }

    return !isGlobalUnicastIpv6(host);
  }

  return !host.includes(".");
}

export function assertReleaseApiUrl(url: string): void {
  const trimmed = url.trim();
  let parsed: URL;
  try {
    parsed = new URL(trimmed);
  } catch {
    throw new ReleaseApiUrlError(
      `Release builds refuse an unusable API URL. Set EXPO_PUBLIC_API_URL to a public HTTPS URL, or leave it unset to use ${PRODUCTION_API_URL}.`,
    );
  }

  if (parsed.username || parsed.password) {
    throw new ReleaseApiUrlError(
      `Release builds refuse an API URL with embedded credentials. Set EXPO_PUBLIC_API_URL to a public HTTPS URL, or leave it unset to use ${PRODUCTION_API_URL}.`,
    );
  }

  if (parsed.protocol !== "https:") {
    throw new ReleaseApiUrlError(
      `Release builds refuse an HTTP API URL. Set EXPO_PUBLIC_API_URL to a public HTTPS URL, or leave it unset to use ${PRODUCTION_API_URL}.`,
    );
  }

  if (isDevelopmentHost(parsed.hostname)) {
    throw new ReleaseApiUrlError(
      `Release builds refuse a development API host (${normalizeHostname(parsed.hostname)}). Set EXPO_PUBLIC_API_URL to a public HTTPS URL, or leave it unset to use ${PRODUCTION_API_URL}.`,
    );
  }
}
