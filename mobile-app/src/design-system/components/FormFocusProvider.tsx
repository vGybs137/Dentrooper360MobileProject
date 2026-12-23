import {
  createContext,
  useCallback,
  useContext,
  useRef,
  type ReactNode,
  type RefObject,
} from "react";
import type { View } from "react-native";

type FormFocusContextValue = {
  focusField: (field: View) => void;
  onInputBlur?: () => void;
};

const FormFocusContext = createContext<FormFocusContextValue | null>(null);

type FormFocusProviderProps = {
  contentRef: RefObject<View | null>;
  onInputFocus: (scrollY?: number) => void;
  onInputBlur?: () => void;
  children: ReactNode;
};

export function FormFocusProvider({
  contentRef,
  onInputFocus,
  onInputBlur,
  children,
}: FormFocusProviderProps) {
  const focusField = useCallback(
    (field: View) => {
      const content = contentRef.current;
      if (!content) {
        onInputFocus();
        return;
      }

      field.measureLayout(
        content,
        (_x, y) => {
          onInputFocus(y);
        },
        () => {
          onInputFocus();
        },
      );
    },
    [contentRef, onInputFocus],
  );

  return (
    <FormFocusContext.Provider value={{ focusField, onInputBlur }}>
      {children}
    </FormFocusContext.Provider>
  );
}

export function useFormFocusField() {
  const context = useContext(FormFocusContext);
  const fieldRef = useRef<View>(null);

  const reportFocus = useCallback(
    (fallback?: () => void) => {
      if (fieldRef.current && context) {
        context.focusField(fieldRef.current);
        return;
      }

      fallback?.();
    },
    [context],
  );

  return {
    fieldRef,
    reportFocus,
    onInputBlur: context?.onInputBlur,
    hasFocusContext: Boolean(context),
  };
}
