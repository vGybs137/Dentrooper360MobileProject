import { useFormFocusField } from "../components/FormFocusProvider";

export function useFormFieldFocus({
  onFocus,
  onBlur,
  onFocusWithoutMeasure,
}: {
  onFocus?: () => void;
  onBlur?: () => void;
  /** Used when no scroll-measure context is available (e.g. add-appointment sheet). */
  onFocusWithoutMeasure?: () => void;
} = {}) {
  const { fieldRef, reportFocus, onInputBlur: contextBlur } =
    useFormFocusField();

  return {
    fieldRef,
    handleFocus: () => {
      onFocus?.();
      reportFocus(onFocusWithoutMeasure);
    },
    handleBlur: () => {
      contextBlur?.();
      onBlur?.();
    },
  };
}
