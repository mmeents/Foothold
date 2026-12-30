using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace FootholdApp.Extensions {
  public static class LaunchFolderExt {

    public static void LaunchFolder(bool isFolder, string folderPath) {
      try {
        if (string.IsNullOrWhiteSpace(folderPath)) {
          throw new ArgumentException("Folder path cannot be null or whitespace.", nameof(folderPath));
        }
        if (!System.IO.Directory.Exists(folderPath)) {
          throw new System.IO.DirectoryNotFoundException($"The specified folder does not exist: {folderPath}");
        }
        var aPath = isFolder ? Path.GetDirectoryName(folderPath + Path.DirectorySeparatorChar) : Path.GetDirectoryName(folderPath);
        try {
          System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo {
            FileName = aPath,
            UseShellExecute = true,
            Verb = "open"
          });
        } catch (Exception ex) {
          throw new InvalidOperationException($"Failed to launch the folder: {folderPath}", ex);
        }
      } catch (Exception ex) {
        // Log the exception or handle it as needed
        MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
      }

    }
  }
}
