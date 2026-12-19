export class ClinicContextChangedError extends Error {
  constructor() {
    super("Clinic or session changed before this operation finished.");
    this.name = "ClinicContextChangedError";
  }
}
