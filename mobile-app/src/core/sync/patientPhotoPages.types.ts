export type PatientPhotoRecord = {
  id: string;
  profilePhoto: string | null;
};

export type PatientPhotoPage = {
  photos: PatientPhotoRecord[];
  hasMore: boolean;
  nextPatientId: string | null;
  updatedAfter: number | null;
};

export type PatientPhotoCursor = {
  updatedAfter: number;
  afterPatientId: string;
};

export type PatientPhotoPageSync = {
  loadCursor: () => Promise<PatientPhotoCursor | null>;
  saveCursor: (cursor: PatientPhotoCursor) => Promise<void>;
  fetchPage: (cursor: PatientPhotoCursor | null) => Promise<PatientPhotoPage>;
  apply: (photos: PatientPhotoRecord[]) => Promise<void>;
  now?: () => number;
  budgetMs?: number;
};
