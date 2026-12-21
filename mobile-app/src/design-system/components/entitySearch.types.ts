export type EntitySearchEmptyCopy = {
  error: string;
  noMatch: (trimmedQuery: string) => string;
  noMatchFallback: string;
};
