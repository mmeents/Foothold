using Foothold.Core.Extensions;

namespace Foothold.Core.Models {
  public class TodoTemplateModel {    
    public ItemDto? Todo { get; set; }
    public ItemDto? Target { get; set; }
  }

  public static class TodoExts { 
    public static async Task<TodoTemplateModel> TodoToTemplateModel(this FootholdDb context, ItemDto TodoItem, ItemDto? refItem, CancellationToken cancellationToken) {      
      var todoItem = await context.GetItemDtoById(TodoItem.Id, cancellationToken);
      var refModel = refItem != null ? await context.GetItemDtoById(refItem.Id, cancellationToken) : null;      
      var result = new TodoTemplateModel {        
        Todo = todoItem,
        Target = refModel,
      };
      return result;
    }
    
  }


}


