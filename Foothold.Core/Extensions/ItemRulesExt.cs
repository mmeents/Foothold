using Foothold.Core.Enums;

namespace Foothold.Core.Extensions {

  /// <summary>What the owner can add and remove by hand, by type. The tree's menu follows these, and so do the handlers.</summary>
  public static class ItemRulesExt {

    /// <summary>The types that go under this one. Files and folders have commands of their own.</summary>
    public static AItemType[] AddableTypes(this AItemType parent) => parent switch {
      AItemType.CredentialStoreModel => [AItemType.GitHubCredentialModel],
      AItemType.TeamModel => [AItemType.TeamMemberModel, AItemType.TeamModel],
      AItemType.DeskRolesModel => [AItemType.DeskRoleModel],
      AItemType.WorkGroupModel => [AItemType.DeskModel, AItemType.WorkGroupModel],
      AItemType.DeskModel => [AItemType.TodoModel],
      AItemType.PresenceClaudeGatewayModel => [AItemType.PresModelClaudeModel],     // the others list their own
      _ => []
    };

    /// <summary>False for what the first session builds, since nothing would bring it back, and for gateways.</summary>
    public static bool CanBeRemoved(this AItemType type, AItemType? parent) => type switch {
      AItemType.OrganizationModel or AItemType.MachineModel => false,
      AItemType.GatewaysModel or AItemType.PresenceAppUiGatewayModel or AItemType.PresModelHumanModel => false,
      // These follow their switches on the Gateways item.
      AItemType.PresenceLmStudioGatewayModel or AItemType.PresenceClaudeGatewayModel or AItemType.PresenceGrokGatewayModel => false,
      AItemType.CredentialStoreModel or AItemType.DeskRolesModel or AItemType.DeskLogModel => false,
      AItemType.WorkGroupModel or AItemType.TeamModel => parent != AItemType.MachineModel,
      _ => true
    };

    /// <summary>What can be added by hand can be copied by hand, except a credential: its secret should be in one place.</summary>
    public static bool CanBeDuplicated(this AItemType type, AItemType? parent) =>
      parent is { } p && type != AItemType.GitHubCredentialModel && p.AddableTypes().Contains(type);

    /// <summary>The types it can be dragged onto. Empty for what stays where it is.</summary>
    public static AItemType[] MoveTargets(this AItemType type) => type switch {
      AItemType.RelativeFileModel or AItemType.RelativeFolderModel => [AItemType.ProjectFolderModel, AItemType.RelativeFolderModel],
      AItemType.ProjectFolderModel => [AItemType.OrganizationModel, AItemType.MachineModel],     // only in the tree, not on disk
      AItemType.WorkGroupModel or AItemType.DeskModel => [AItemType.WorkGroupModel],
      AItemType.TodoModel => [AItemType.DeskModel, AItemType.DeskLogModel],
      _ => []
    };

    /// <summary>What can't be removed can't be moved either: the machine's own work group has to stay under it.</summary>
    public static bool CanBeMoved(this AItemType type, AItemType? parent) => type.MoveTargets().Length > 0 && type.CanBeRemoved(parent);

    /// <summary>Its name, path and text come from the disk rather than the database.</summary>
    public static bool IsOnDisk(this AItemType type) => type is AItemType.RelativeFileModel or AItemType.RelativeFolderModel;
  }
}
