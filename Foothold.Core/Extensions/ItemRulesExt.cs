using Foothold.Core.Enums;

namespace Foothold.Core.Extensions {

  /// <summary>What the owner can add and remove by hand, by type. The tree's menu follows these, and so do the handlers.</summary>
  public static class ItemRulesExt {

    /// <summary>The types that go under this one. Files and folders have commands of their own.</summary>
    public static AItemType[] AddableTypes(this AItemType parent) => parent switch {
      AItemType.CredentialStoreModel => [AItemType.GitHubCredentialModel],
      AItemType.TeamModel => [AItemType.TeamMemberModel],
      AItemType.DeskRolesModel => [AItemType.DeskRoleModel],
      AItemType.WorkGroupModel => [AItemType.DeskModel, AItemType.WorkGroupModel],
      AItemType.DeskModel => [AItemType.TodoModel],
      _ => []
    };

    /// <summary>False for what the first session builds. Only that session does, so nothing would bring it back.</summary>
    public static bool CanBeRemoved(this AItemType type, AItemType? parent) => type switch {
      AItemType.OrganizationModel or AItemType.MachineModel => false,
      AItemType.GatewaysModel or AItemType.PresenceAppUiGatewayModel or AItemType.PresModelHumanModel => false,
      AItemType.CredentialStoreModel or AItemType.TeamModel or AItemType.DeskRolesModel or AItemType.DeskLogModel => false,
      AItemType.WorkGroupModel => parent != AItemType.MachineModel,
      _ => true
    };

    /// <summary>Its name, path and text come from the disk rather than the database.</summary>
    public static bool IsOnDisk(this AItemType type) => type is AItemType.RelativeFileModel or AItemType.RelativeFolderModel;
  }
}
