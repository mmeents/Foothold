namespace FootholdApp.Components {

  /// <summary>Asks for one name. Most of the menu's "Add" entries need nothing else.</summary>
  public static class NamePrompt {

    /// <returns>The trimmed name, or null when the user cancelled.</returns>
    public static string? Ask(IWin32Window? owner, string title, string initial = "") {
      using var form = new Form {
        Text = title, ClientSize = new Size(420, 92), FormBorderStyle = FormBorderStyle.FixedDialog,
        StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false
      };
      var box = new TextBox { Location = new Point(12, 14), Width = 396, Text = initial };
      var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(226, 52), Size = new Size(88, 30) };
      var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(320, 52), Size = new Size(88, 30) };
      void EnableOk() => ok.Enabled = !string.IsNullOrWhiteSpace(box.Text);
      box.TextChanged += (_, _) => EnableOk();
      EnableOk();
      form.Controls.Add(box);
      form.Controls.Add(ok);
      form.Controls.Add(cancel);
      form.AcceptButton = ok;
      form.CancelButton = cancel;
      return form.ShowDialog(owner) == DialogResult.OK ? box.Text.Trim() : null;
    }
  }
}
