using Foothold.Core.Models;

namespace Foothold.Core.Interfaces {
  public interface IAmAFieldViewer {
    public ItemPropertyDto? Field { get; set; }
    public int LabelRight { get; set; }
    public string PropertyName { get; set; }
    public string PropertyValue { get; set; }
    public bool Modified { get; set; }
    public bool Enabled { get; set; }
    public void ResetToField();
  }

  public interface IAmAFieldEditor : IAmAFieldViewer {
    public ColumnUIConfig? ColumnConfig { get; set; }
    public event EventHandler? ValueChanged;
    public void CommitToField();
  }

  public interface IEditStateAware {
    void SetEditingState(bool editing);
  }

  /// <summary>What the lookup, reference, command and template editors ask for.</summary>
  public interface IComboBoxDataProvider {
    Task<IEnumerable<ItemLookup>> GetTypesAsync();
    Task<IEnumerable<ItemLookup>> GetValuesAsync(int? itemTypeId, int? propertyItemId = null);
    Task<string> RenderTemplate(ItemPropertyDto field, CancellationToken cancellationToken);
  }
}
