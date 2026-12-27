using Foothold.Core.Entities;
using Foothold.Core.Interfaces;
using Foothold.Core.Service;

namespace Foothold.Core.Models {
  public class ColumnUIConfig {
    public AEditorType? EditorType { get; set; }
    public bool ReadOnly { get; set; } = false;
    public string? LabelText { get; set; } = null;     // null = the property's name
    public Dictionary<string, object> Properties { get; set; } = new();
  }

  public static class ColumnUIConfigExtensions {
    public static ColumnUIConfig UseEditor(this ColumnUIConfig config, AEditorType editorType) {
      config.EditorType = editorType;
      return config;
    }

    public static ColumnUIConfig AsReadOnly(this ColumnUIConfig config) {
      config.ReadOnly = true;
      return config;
    }

    public static ColumnUIConfig WithLabelText(this ColumnUIConfig config, string labelText) {
      config.LabelText = labelText;
      return config;
    }

    public static ColumnUIConfig SetProperty(this ColumnUIConfig config, string key, object value) {
      config.Properties[key] = value;
      return config;
    }

    public static ColumnUIConfig WithLookupProvider(this ColumnUIConfig config, IComboBoxDataProvider provider) =>
      config.SetProperty("DataProvider", provider);

    public static ColumnUIConfig WithCryptoProvider(this ColumnUIConfig config, ICryptoService service) =>
      config.SetProperty("CryptoService", service);
  }
}
