import ExpoModulesCore
import Foundation

public class ClinicFileProtectionModule: Module {
  public func definition() -> ModuleDefinition {
    Name("ClinicFileProtection")

    Function("excludeFromBackup") { (uri: String) throws -> Bool in
      guard var url = Self.fileUrl(from: uri) else {
        return false
      }
      guard FileManager.default.fileExists(atPath: url.path) else {
        return false
      }

      var values = URLResourceValues()
      values.isExcludedFromBackup = true
      try url.setResourceValues(values)
      try FileManager.default.setAttributes(
        [.protectionKey: FileProtectionType.complete],
        ofItemAtPath: url.path
      )
      return true
    }
  }

  private static func fileUrl(from uri: String) -> URL? {
    if uri.hasPrefix("file://") {
      return URL(string: uri)
    }
    return URL(fileURLWithPath: uri)
  }
}
