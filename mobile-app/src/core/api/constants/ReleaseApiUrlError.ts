export class ReleaseApiUrlError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "ReleaseApiUrlError";
  }
}
