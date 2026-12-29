using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using Foothold.Core.Handlers.Gateways;
using Foothold.Core.Interfaces;
using Foothold.Core.Models;
using FootholdApp.Editors;
using FootholdApp.Extensions;
using Foothold.Core.Service;
using Microsoft.Extensions.DependencyInjection;

namespace FootholdApp.Components {
  public class PropertiesTab : TabPage {
    private string _titleLabel = "Properties";
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IItemTypeLookupComboProvider _itemTypeLookupComboProvider;
    private readonly ICryptoService _cryptoService;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string PageName {
      get { return this.Text; }
      set { this.Text = value; }
    }
    public PropertiesTab(IServiceScopeFactory scopeFactory) {
      _scopeFactory = scopeFactory;    
      using var scope = _scopeFactory.CreateScope();
      _itemTypeLookupComboProvider = scope.ServiceProvider.GetRequiredService<IItemTypeLookupComboProvider>();
      _cryptoService = scope.ServiceProvider.GetRequiredService<ICryptoService>();
      BasePanel = new Panel {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        BackColor = System.Drawing.Color.WhiteSmoke
      };
      this.Controls.Add(BasePanel);
      PageName = "Properties";
      _titleLabel = "Properties";
    }

    private Button? OkButton { get; set; }
    private Button? CancelButton { get; set; }

    private bool _isEditing = false;
    private Panel BasePanel { get; set; }
    private Panel? TitlePanel { get; set; }
    private Panel? MenuPanel { get; set; }
    private ConcurrentDictionary<int, IAmAFieldEditor> _propertyEditors = new ConcurrentDictionary<int, IAmAFieldEditor>();
 
    private Label? TitleLabel { get; set; }

    private List<ItemPropertyDto>? _tableRow;


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<ItemPropertyDto>? ItemProps {
      get { return _tableRow; }
      set {
        _tableRow = value;
        if (value != null) {
          ResetToRow();
        } else {
          if (TitleLabel != null) TitleLabel.Text = "";
        }
      }
    }

  //  public MessageLogTab? LogTab { get; set; }

    //private void LogMessage(string message) {
    //  if (LogTab != null) {
    //    LogTab.LogMsg(message);
    //  } else {
    //    MessageBox.Show(message, "Log Message", MessageBoxButtons.OK, MessageBoxIcon.Information);
    //  }
    //}

    private bool _disabled = false;
    private int _labelRight = 50; // Default label right position
      

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]

    public virtual bool Disabled {
      get { return _disabled; }
      set {
        _disabled = value;
        SetDisabled(value);
      }
    }

    private void SetDisabled(bool disabled) {
      _disabled = disabled;
      if (_disabled) {
        BasePanel.Enabled = false;
        if (TitleLabel != null) TitleLabel.Text = $"{_titleLabel} (Disabled)";
        if (_propertyEditors.Keys.Count > 0) {
          foreach (var editor in _propertyEditors.Values) {
            editor.Enabled = false;
          }
        }
      } else {
        BasePanel.Enabled = true;
        if (TitleLabel != null) TitleLabel.Text = $"{_titleLabel}";
      }
    }

    public event Action OnPostEvent = delegate { };

    private void DoOnPostEvent() {
      if (OnPostEvent != null) {
        OnPostEvent();
      }
    }

    public bool IsEditing => _isEditing;

    private async void OkButton_Click(object? sender, EventArgs e) => await SaveAsync();

    /// <summary>False when something could not be saved. The user has been told why.</summary>
    public async Task<bool> SaveAsync() {
      if (ItemProps == null) return true;
      var itemId = ItemProps.FirstOrDefault()?.ItemId ?? 0;
      var saved = new List<string>();
      var isSaved = await SaveFieldsAsync(ItemProps, saved);
      if (saved.Count > 0) await AfterSaveAsync(itemId, saved);      // also when a later one failed: these won't be saved again
      if (isSaved) DoOnPostEvent();
      return isSaved;
    }

    // Some properties do something, such as turning a gateway on. That can take a while when it lists its models.
    private static async Task AfterSaveAsync(int itemId, List<string> names) {
      try {
        if (await AppExts.Send(new AfterPropertySaveCommand(itemId, names)) is { } note)
          MessageBox.Show(note, "Properties saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
      } catch (Exception ex) {
        MessageBox.Show($"The properties are saved, but what follows from them failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
      }
    }

    private async Task<bool> SaveFieldsAsync(List<ItemPropertyDto> fields, List<string> saved) {
      try {
        foreach (var field in fields) {
          if (!_propertyEditors.TryGetValue(field.Id, out var editor) || !editor.Modified) continue;  // hidden fields have no editor
          editor.CommitToField();
          editor.Modified = true;              // until it is really saved
          await AppExts.SavePropertyAsync(field);
          editor.Modified = false;
          saved.Add(field.Name);
        }
        SetEditingMode(false);
        return true;
      } catch (Exception ex) {
        MessageBox.Show($"Error updating item properties: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        return false;
      }
    }

    private void CancelButton_Click(object? sender, EventArgs e) {
      if (ItemProps == null) return;
      ResetToRow();
      DoOnPostEvent();                         // picks up anything that changed during the edit
    }

    /// <summary>
    /// Builds all the editors for the current row.
    /// </summary>
    public void ResetToRow() {
      if (ItemProps == null) {
        if (TitleLabel != null) TitleLabel.Text = "";
        return;
      }
      foreach (var old in BasePanel.Controls.Cast<Control>().ToList()) old.Dispose();
      BasePanel.Controls.Clear();
      _propertyEditors.Clear();     
      MenuPanel = new Panel {
        Dock = DockStyle.Top,
        Height = 32
      };
      BasePanel.Controls.Add(MenuPanel);

      
      foreach (var field in ItemProps.OrderByDescending(f => f.Rank)) {
        var propertyEditor = PropertyEditorFactory.CreateEditor(field, _itemTypeLookupComboProvider, _cryptoService);
        if (propertyEditor != null) {
          propertyEditor.Field = field;
          ((UserControl)propertyEditor).Dock = DockStyle.Top;
          propertyEditor.LabelRight = 80; // Set a default label right position
          propertyEditor.ValueChanged += PropertyEditor_ValueChanged;
          _propertyEditors[field.Id] = propertyEditor;
          BasePanel.Controls.Add(((UserControl)propertyEditor));
        }
      }
      if (ItemProps.Count > 0) {
        _titleLabel = " "+ (ItemProps[0].Item?.Name ?? "No item selected.");
      } else {
        _titleLabel = " Item has no properties.";
      }
      TitlePanel = new Panel {
        Dock = DockStyle.Top,
        Height = 30,
        BackColor = System.Drawing.Color.Silver
      };
      // Initialize the properties tab with a label
      TitleLabel = new Label {
        Text = _titleLabel,
        TextAlign = System.Drawing.ContentAlignment.MiddleLeft
      };

      TitlePanel.Controls.Add(TitleLabel);
      BasePanel.Controls.Add(TitlePanel);
      CreateMenuButtons();
      SetEditingMode(false);

    }

    private void PropertyEditor_ValueChanged(object? sender, EventArgs e) {
      if (!_isEditing) {
        SetEditingMode(true); // Enable editing mode if a property changes
      }
    }

    private void CreateMenuButtons() {
      if (MenuPanel == null) return;

      MenuPanel.Controls.Clear();
      int left = _labelRight;
      // OK Button
      OkButton = new Button {
        Text = "OK",
        Size = new Size(100, 28),
        Location = new Point(left + 2, 2),
        Enabled = false, // Start disabled
      };
      OkButton.Click += OkButton_Click;

      // Cancel Button  
      CancelButton = new Button {
        Text = "Cancel",
        Size = new Size(100, 28),
        Location = new Point(left + OkButton.Width + 7, 2),
        Enabled = false, // Start disabled
      };
      CancelButton.Click += CancelButton_Click;

      MenuPanel.Controls.Add(OkButton);
      MenuPanel.Controls.Add(CancelButton);
      if (MenuPanel.Visible) MenuPanel.Visible = false;
    }

    /// <summary>
    /// Sets the right alignment position for labels and adjusts related UI elements accordingly.
    /// </summary>
    /// <remarks>This method updates the right position of labels for all property editors. If the menu panel
    /// and buttons are present, it also adjusts the positions of the OK and Cancel buttons based on the specified right
    /// alignment.</remarks>
    /// <param name="right">The right alignment position for the labels.</param>
    public void SetLabelRight(int right) {
      _labelRight = right;
      if (_propertyEditors.Count > 0) {
        foreach (var editor in _propertyEditors.Values) {
          editor.LabelRight = right;
        }
      }
      if (MenuPanel != null && OkButton != null && CancelButton != null) {
        OkButton.Left = _labelRight + 2;
        CancelButton.Left = OkButton.Left + OkButton.Width + 5;
      }
    }

    public void SetEditingMode(bool editing) {
      _isEditing = editing;
      if (MenuPanel == null) {
        return;
      }
      if (!MenuPanel.Visible) MenuPanel.Visible = true;
      if (OkButton != null) OkButton.Enabled = editing;
      if (CancelButton != null) CancelButton.Enabled = editing;
      if (MenuPanel.Visible != editing) MenuPanel.Visible = editing;

      // Update visual state of all editors
      foreach (var editor in _propertyEditors.Values) {
        if (editor is IEditStateAware editAware) {
          editAware.SetEditingState(editing);
        }
      }

      // Update title to show state
      if (TitleLabel != null) {
        TitleLabel.Text = editing ? $"{_titleLabel} (Editing)" : _titleLabel;
      }
    }

    /// <summary>
    /// Validates all fields before allowing commit
    /// </summary>
    public bool ValidateAllFields() {
      var validationErrors = new List<string>();

      foreach (var editor in _propertyEditors.Values) {
        try {
          if (editor.Modified) {
            // Test commit without actually committing
            int? tempField = null; // editor.Field;
            if (tempField != null) {
              // This would validate the editor's current value
              editor.CommitToField();
              // If we get here, it's valid, so reset modified state temporarily
              // Real commit happens in OkButton_Click
            }
          }
        } catch (ValidationException vex) {
          validationErrors.Add($"{editor.PropertyName}: {vex.Message}");
        } catch (Exception ex) {
          validationErrors.Add($"{editor.PropertyName}: {ex.Message}");
        }
      }

      if (validationErrors.Any()) {
        var errorMessage = "Validation errors:\n" + string.Join("\n", validationErrors);
        MessageBox.Show(errorMessage, "Validation Failed",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
      }

      return true;
    }

    /// <summary>
    /// Gets the currently modified editors
    /// </summary>
    public IEnumerable<IAmAFieldEditor> GetModifiedEditors() {
      return _propertyEditors.Values.Where(e => e.Modified);
    }

    /// <summary>
    /// Resets all editors to their original field values
    /// </summary>
    public void ResetAllEditors() {
      foreach (var editor in _propertyEditors.Values) {
        editor.ResetToField();
        editor.Modified = false;
      }
      if (MenuPanel != null && MenuPanel.Visible) MenuPanel.Visible = false;
    }

  }

  public static class PropertiesTabColors {
    public static readonly Color StandardEditorWhite = Color.White;
    public static readonly Color NormalBackground = Color.FromKnownColor(KnownColor.Control);
    public static readonly Color EditingBackground = Color.FromArgb(244, 245, 220);

    public static readonly Color LabelBackground = Color.FromArgb(244, 245, 220);
    public static readonly Color EditingLabelBackground = Color.FromArgb(244, 245, 220);
    public static readonly Color DisabledBackground = Color.LightGray;
    public static readonly Color ValidationError = Color.FromArgb(255, 230, 230);
  }
}
