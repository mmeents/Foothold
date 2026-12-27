using Foothold.Core.Enums;
using Foothold.Core.Entities;
using Foothold.Core.Interfaces;
using Foothold.Core.Models;
using Foothold.Core.Service;

namespace FootholdApp.Editors {


  /// <summary>
  /// Factory for creating property editors based on column types and metadata
  /// </summary>
  public static class PropertyEditorFactory {

    /// <summary>
    /// Creates an editor based on the column type with automatic type inference
    /// </summary>
    public static IAmAFieldEditor? CreateEditor(ItemPropertyDto field, IItemTypeLookupComboProvider itemTypeLookupComboProvider, ICryptoService cryptoService) {
      
      AEditorType editorType = (field==null || field.EditorTypeId == null) ? AEditorType.String : (AEditorType)field.EditorTypeId;
      if (editorType == AEditorType.Hidden || editorType == AEditorType.None) { 
        return null;
      }
      ColumnUIConfig? config = new ColumnUIConfig();            
      config.WithCryptoProvider(cryptoService).WithLookupProvider(itemTypeLookupComboProvider).UseEditor(editorType);
      return CreateEditor(editorType, config, field);
    }

    /// <summary>
    /// Creates an editor of a specific type
    /// </summary>
    public static IAmAFieldEditor? CreateEditor(AEditorType editorType, ColumnUIConfig? config, ItemPropertyDto? field = null) {
      IAmAFieldEditor editor = editorType switch {
        AEditorType.Boolean => new BooleanPropertyEditor(),
        AEditorType.Integer => new NumericPropertyEditor(),
        AEditorType.String => new TextPropertyEditor(),
        AEditorType.Password => new PasswordPropertyEditor(),
        AEditorType.LookupType => new ComboBoxPropertyEditor(),      
        AEditorType.FileName => new FilePickerPropertyEditor(),
        AEditorType.Memo => new MemoPropertyEditor(),
        AEditorType.Folder => new FolderPickerPropertyEditor(),
        AEditorType.RelativeFolder => new FolderPickerPropertyEditor(),
        AEditorType.Url => new UrlPropertyEditor(),
        AEditorType.Reference => new ReferencePropertyEditor(),
        AEditorType.Template => new TemplatePropertyEditor(),
        AEditorType.CmdPicker => new CmdPickerPropertyEditor(),
        _ => new TextPropertyEditor()
      };
      if (config != null) {
        editor.ColumnConfig = config;
      }
      if (editor != null && field != null) {
        editor.Field = field;
      }

      return editor;
    }    

  }

  /// <summary>
  /// Attribute for marking editors with their supported column types
  /// </summary>
  [AttributeUsage(AttributeTargets.Class)]
  public class PropertyEditorAttribute : Attribute {
    public ADataType[] SupportedTypes { get; }
    public AEditorType EditorType { get; }

    public PropertyEditorAttribute(AEditorType editorType, params ADataType[] supportedTypes) {
      EditorType = editorType;
      SupportedTypes = supportedTypes;
    }
  }


}
