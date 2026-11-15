const GUID_RE =
  /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/;

export type ValidatedQrPayload = {
  customerId: string;
  productId: string;
};

export function parseValidatedQrPayload(data: string): ValidatedQrPayload | null {
  if (!data) {
    return null;
  }

  const parts = data.split("|");
  if (parts.length !== 2) {
    return null;
  }

  const [productId, customerId] = parts;
  if (!productId || !customerId) {
    return null;
  }

  if (!GUID_RE.test(productId) || !GUID_RE.test(customerId)) {
    return null;
  }

  return { customerId, productId };
}
