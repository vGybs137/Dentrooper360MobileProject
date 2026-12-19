const REDACTED_KEYS = new Set([
  "authorization",
  "password",
  "access_token",
  "refresh_token",
  "token",
  "device_api_key",
  "deviceapikey",
  "username",
  "user_name",
  "email",
  "email_address",
  "emailaddress",
  "first_name",
  "firstname",
  "father_name",
  "fathername",
  "last_name",
  "lastname",
  "full_name",
  "fullname",
  "phone",
  "phone_number",
  "phonenumber",
  "country_code",
  "countrycode",
  "address",
  "birth_date",
  "birthdate",
  "profile_photo",
  "profilephoto",
  "photo",
  "photos",
]);

export function redactHttpLogValue(value: unknown): unknown {
  if (Array.isArray(value)) {
    return value.map(redactHttpLogValue);
  }

  if (value && typeof value === "object") {
    return Object.fromEntries(
      Object.entries(value as Record<string, unknown>).map(([key, nested]) => [
        key,
        REDACTED_KEYS.has(key.toLowerCase())
          ? "[redacted]"
          : redactHttpLogValue(nested),
      ]),
    );
  }

  return value;
}
