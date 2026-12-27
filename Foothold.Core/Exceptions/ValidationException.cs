namespace Foothold.Core.Exceptions {

  /// <summary>A value typed into an editor can't be saved. The message is shown to the user.</summary>
  public class ValidationException(string message) : Exception(message) { }
}
