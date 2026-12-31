import crypto from "node:crypto";
import Module from "node:module";

/**
 * Node-only module shim for pure TypeScript hardening tests executed via `tsx`.
 * Cross-module imports resolve through public module barrels (`@/shared`,
 * `@/core/api`, `@/core/security`, etc.), whose transitive imports include
 * `react-native` (shipped as untranspiled Flow source) and Expo native bridges.
 * Individual tests may still install narrower `Module._load` stubs on top of this.
 */

if (typeof globalThis.__DEV__ === "undefined") {
  globalThis.__DEV__ = false;
}

if (typeof globalThis.expo === "undefined") {
  globalThis.expo = {
    EventEmitter: class EventEmitter {},
    NativeModule: class NativeModule {},
    SharedObject: class SharedObject {},
  };
}

const nativeStubs = {
  "react-native": {
    Platform: {
      OS: "ios",
      select: (specifics) => specifics?.ios ?? specifics?.default,
    },
    AppState: {
      currentState: "active",
      addEventListener: () => ({ remove: () => undefined }),
    },
    Appearance: {
      getColorScheme: () => "light",
      addChangeListener: () => ({ remove: () => undefined }),
    },
    I18nManager: {
      isRTL: false,
      allowRTL: () => undefined,
      forceRTL: () => undefined,
    },
    Keyboard: {
      addListener: () => ({ remove: () => undefined }),
      dismiss: () => undefined,
    },
    Linking: {
      canOpenURL: async () => false,
      openURL: async () => undefined,
    },
    StyleSheet: {
      create: (styles) => styles,
      flatten: (style) => style,
      hairlineWidth: 1,
    },
    Alert: { alert: () => undefined },
    useColorScheme: () => "light",
    useWindowDimensions: () => ({ width: 390, height: 844, scale: 3, fontScale: 1 }),
  },
  "react-native-safe-area-context": {
    useSafeAreaInsets: () => ({ top: 0, right: 0, bottom: 0, left: 0 }),
    SafeAreaProvider: ({ children }) => children,
  },
  "expo-constants": {
    default: { expoConfig: null },
    expoConfig: null,
  },
  "expo-crypto": {
    randomUUID: () => crypto.randomUUID(),
    getRandomBytes: (size) => crypto.randomBytes(size),
    getRandomBytesAsync: async (size) => crypto.randomBytes(size),
    getRandomValues: (array) => crypto.webcrypto.getRandomValues(array),
  },
  "expo-secure-store": {
    AFTER_FIRST_UNLOCK_THIS_DEVICE_ONLY: "AFTER_FIRST_UNLOCK_THIS_DEVICE_ONLY",
    getItemAsync: async () => null,
    setItemAsync: async () => undefined,
    deleteItemAsync: async () => undefined,
  },
  "expo-local-authentication": {
    hasHardwareAsync: async () => false,
    isEnrolledAsync: async () => false,
    supportedAuthenticationTypesAsync: async () => [],
    authenticateAsync: async () => ({ success: false }),
  },
  "expo-device": {
    modelName: "TestDevice",
    osName: "iOS",
    osVersion: "18.0",
  },
  "expo-application": {
    nativeApplicationVersion: "1.0.0",
  },
  "expo-file-system": {
    File: class FakeFile {
      exists = false;
      open() {
        return {
          readBytes: () => new Uint8Array(0),
          close: () => undefined,
        };
      }
      delete() {}
      moveSync() {}
    },
  },
  "expo-file-system/legacy": {
    documentDirectory: "file:///tmp/",
    getInfoAsync: async () => ({ exists: false }),
    deleteAsync: async () => undefined,
    getFreeDiskStorageAsync: async () => 1024 * 1024 * 1024,
  },
  "expo-sqlite": {
    openDatabaseAsync: async () => ({ closeAsync: async () => undefined }),
  },
  "@react-native-community/netinfo": {
    default: {
      fetch: async () => ({ isConnected: true, isInternetReachable: true, type: "wifi" }),
      addEventListener: () => () => undefined,
    },
  },
  "@gorhom/bottom-sheet": {
    BottomSheetTextInput: () => null,
    TouchableOpacity: () => null,
  },
  "react-native-gesture-handler": {
    Pressable: () => null,
  },
  "react-native-reanimated": {
    default: {
      View: () => null,
      Text: () => null,
      Image: () => null,
      createAnimatedComponent: (component) => component,
    },
    Easing: {
      bezier: () => () => 0,
      out: () => () => 0,
      inOut: () => () => 0,
      quad: () => 0,
      cubic: () => 0,
    },
    createAnimatedComponent: (component) => component,
    useSharedValue: (initial) => ({ value: initial }),
    useAnimatedStyle: () => ({}),
    withTiming: (value) => value,
    withSpring: (value) => value,
  },
  "expo-blur": { BlurView: () => null },
  "expo-image": { Image: () => null },
  "expo-router": {
    useRouter: () => ({ push: () => undefined, back: () => undefined, replace: () => undefined }),
    useSegments: () => [],
  },
  "expo-status-bar": { StatusBar: () => null },
  "expo-symbols": { SymbolView: () => null },
  "expo-system-ui": { setBackgroundColorAsync: async () => undefined },
  nativewind: {
    colorScheme: { set: () => undefined, get: () => "light" },
  },
};

const originalLoad = Module._load;
Module._load = function hardeningPreload(request, parent, isMain) {
  if (typeof request === "string" && request.endsWith(".svg")) {
    return { default: "svg-stub" };
  }
  if (Object.prototype.hasOwnProperty.call(nativeStubs, request)) {
    return nativeStubs[request];
  }
  return originalLoad.call(this, request, parent, isMain);
};
