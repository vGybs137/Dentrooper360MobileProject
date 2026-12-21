export class RemoveClinicError extends Error {
  readonly code: string;

  constructor(code: string, message: string) {
    super(message);
    this.name = "RemoveClinicError";
    this.code = code;
  }
}
