using Foothold.Core.Constants;    
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace Foothold.Core.Extensions {
  public static class ItemPropertyDefaultsExt {

    public static Dictionary<AItemType, List<ItemPropertyDefault>> DefaultProps = new() {

      {
        AItemType.OrganizationModel, new List<ItemPropertyDefault>(){
          new() {Rank = 3, Key = Cx.ItCharter, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() {Rank = 1, Key = Cx.ItRetentionDays, DefaultValue = "3", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer }
        }
      },
//    { AItemType.TeamModel, new List<ItemPropertyDefault>(){ } },
      {
        AItemType.TeamMemberModel,  // roll named taskable digital worker. could be a LM or a agent with tools.
        new List<ItemPropertyDefault>(){
          new() {Rank = 1, Key = Cx.ItPresence, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.PresModelLmStudioModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 2, Key = Cx.ItSystemPrompt, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
        }
      },
//    { AItemType.DeskRolesModel, new List<ItemPropertyDefault>(){ } },
      {
        AItemType.DeskRoleModel,  // roll named models that serve as model for templates moving here from static role model to dynamic. 
        new List<ItemPropertyDefault>(){
          new() {Rank = 2, Key = Cx.ItRoleCommands, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, ReferenceItemTypeId=(int)AItemType.McpCommands, EditorTypeId=(int)AEditorType.CmdPicker },
        }
      },
      #region Harness defaults.
      {
        AItemType.MachineModel, new List<ItemPropertyDefault>(){
          new() {Rank = 3, Key = Cx.ItMachineName, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
        }
      },
      { AItemType.GatewaysModel, new List<ItemPropertyDefault>(){          
          new() {Rank = 2, Key = Cx.ItHasClaudePresence, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
          new() {Rank = 3, Key = Cx.ItHasLmStudioPresence, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
          new() {Rank = 4, Key = Cx.ItHasGrokPresence, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean }
        }
      },      
      {
        AItemType.PresenceLmStudioGatewayModel, new List<ItemPropertyDefault>(){          
          new() {Rank = 3, Key = Cx.ItUrlBase, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 2, Key = Cx.ItApiToken, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Password },
          new() {Rank = 4, Key = Cx.ItReSync, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
        }
      },
      {
        AItemType.PresModelLmStudioModel, new List<ItemPropertyDefault>(){
          new() {Rank = 7, Key = Cx.ItModelDetails, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() {Rank = 8, Key = Cx.ItContextLength, DefaultValue = "100000", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
          new() {Rank = 9, Key = Cx.ItModelName, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },          
          new() {Rank = 10, Key = Cx.ItModelKey, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
        }
      },
//    {  AItemType.PresenceClaudeGatewayModel, new List<ItemPropertyDefault>(){} },
      {
        AItemType.PresModelClaudeModel, new List<ItemPropertyDefault>(){
          new() {Rank = 1, Key = Cx.ItModelKey, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 2, Key = Cx.ItSkipPermissions, DefaultValue = "1", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
        }
      },
      {  // no properties yet.
        AItemType.PresenceGrokGatewayModel, new List<ItemPropertyDefault>(){
          new() {Rank = 4, Key = Cx.ItReSync, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
        }
      },
      {
        AItemType.PresModelGrokModel, new List<ItemPropertyDefault>(){
          new() {Rank = 1, Key = Cx.ItModelKey, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },          
        }
      },

      #endregion
      #region Credentials Vault
      { AItemType.GitHubCredentialModel, new List<ItemPropertyDefault>(){
          new() {Rank = 1, Key = Cx.ItGithubUser, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 2, Key = Cx.ItGithubPAT, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Password },
          new() {Rank = 3, Key = Cx.ItExpires, DefaultValue = "", ValueDataTypeId=(int)ADataType.Date, EditorTypeId=(int)AEditorType.Date},
          new() {Rank = 4, Key = Cx.ItNotes, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
        }
      },
      #endregion
      #region Workgroups start

      {
        AItemType.WorkGroupModel,  new List<ItemPropertyDefault>(){          
          new() {Rank = 5, Key = Cx.ItNotes, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
        }
      },
       {
        AItemType.DeskLogModel,  new List<ItemPropertyDefault>(){
          new() {Rank = 11, Key = Cx.ItEnabled, DefaultValue = "1", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
          new() {Rank = 5, Key = Cx.ItOperator, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TeamMemberModel, EditorTypeId=(int)AEditorType.LookupType },
        }
      },
      {
        AItemType.DeskModel,  new List<ItemPropertyDefault>(){
          new() {Rank = 12, Key = Cx.ItDeskRole, DefaultValue = "0",  ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.DeskRoleModel, EditorTypeId=(int)AEditorType.LookupType },

          new() {Rank = 11, Key = Cx.ItEnabled, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
          new() {Rank = 10, Key = Cx.ItOperator, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TeamMemberModel, EditorTypeId=(int)AEditorType.LookupType },

          new() {Rank = 9, Key = Cx.ItSystemPromptTemplate, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Template },

          new() {Rank = 7, Key = Cx.ItOnSuccessSendTo, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.DeskModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 6, Key = Cx.ItOnFailSendTo, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.DeskModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 5, Key = Cx.ItOnPushbackSendTo, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.DeskModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 4, Key = Cx.ItMaxAttempts, DefaultValue = "3", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
          new() {Rank = 2, Key = Cx.ItCurrentTodo, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TodoModel, EditorTypeId=(int)AEditorType.LookupType },
         }
      },
      {
        AItemType.TodoModel,  new List<ItemPropertyDefault>(){
          new() {Rank = 12, Key = Cx.ItConfirmedReady, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
          new() {Rank = 11, Key = Cx.ItStatus, DefaultValue = ((int)AItemType.TodoNotStarted).ToString(),  ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TodoStatuses, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 10, Key = Cx.ItReferenceItem, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Reference },
          new() {Rank = 9, Key = Cx.ItUserPromptTemplate, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Template },
          new() {Rank = 8, Key = Cx.ItFromTodo, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TodoModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 7, Key = Cx.ItCloseReason, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() {Rank = 6, Key = Cx.ItTodoDepth, DefaultValue= "1", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
        }
      },
      {
        AItemType.TodoAttemptModel,  new List<ItemPropertyDefault>(){
          new() {Rank = 10, Key = Cx.ItStatus, DefaultValue = AItemType.RunInProgress.AsIntString(),  ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.RunStatus, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 9, Key = Cx.ItContinueTodo, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TodoModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 8, Key = Cx.ItSystemPrompt, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() {Rank = 7, Key = Cx.ItUserPrompt, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() {Rank = 6, Key = Cx.ItResponse, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() {Rank = 5, Key = Cx.ItOperator, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TeamModel, EditorTypeId=(int)AEditorType.LookupType },
        }
      },
      #endregion      
            
      #region FileSystem Defaults
      { AItemType.ProjectFolderModel, new List<ItemPropertyDefault>(){
        new() {Rank = 4, Key = Cx.ItIgnoreFolders, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
        new() {Rank = 5, Key = Cx.ItIgnoreFiles, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
        new() {Rank = 6, Key = Cx.ItIgnoreExts, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
        new() {Rank = 7, Key = Cx.ItParsePdfs, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
        }
      },     
//    { AItemType.RelativeFolderModel, new List<ItemPropertyDefault>(){ } },      

      { AItemType.TestSuiteModel, new List<ItemPropertyDefault>() {
          new() {Rank = 2, Key = Cx.ItFilter, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 4, Key = Cx.ItTimeoutSec, DefaultValue = "60", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
        }
      },
      { AItemType.TestResultModel, new List<ItemPropertyDefault>(){
          new() {Rank = 1, Key = Cx.ItCommitSha, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 2, Key = Cx.ItStatus, DefaultValue = AItemType.TestSuiteInProgress.AsIntString(), ValueDataTypeId=(int)ADataType.Int,ReferenceItemTypeId=(int)AItemType.TestSuiteRunStatus, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 3, Key = Cx.ItExitCode, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 4, Key = Cx.ItDuration, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 5, Key = Cx.ItPassedCount, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
          new() {Rank = 6, Key = Cx.ItFailedCount, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
          new() {Rank = 7, Key = Cx.ItSkippedCount, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
      } },

      { AItemType.GithubRepoModel, new List<ItemPropertyDefault>() {
          new() {Rank = 19, Key = Cx.ItGithubCreds, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.GitHubCredentialModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 18, Key = Cx.ItRepoUrl, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 17, Key = Cx.ItRemoteName, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 16, Key = Cx.ItCurrentBranch, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.GithubRepoBranchModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 15, Key = Cx.ItLastCommitSha, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 14, Key = Cx.ItLastStatusChk, DefaultValue = "", ValueDataTypeId=(int)ADataType.DateTime, EditorTypeId=(int)AEditorType.Date },
          new() {Rank = 13, Key = Cx.ItIsDirty, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
          new() {Rank = 12, Key = Cx.ItModifiedCount, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },          
          new() {Rank = 10, Key = Cx.ItUntrackedFiles, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer }
        }
      },
      { 
        AItemType.GithubRepoBranchModel, new List<ItemPropertyDefault>() {
          new() {Rank = 20, Key = Cx.ItBranchName, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 19, Key = Cx.ItFriendlyName, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 17, Key = Cx.ItIsRemote, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
          new() {Rank = 16, Key = Cx.ItTrackedBranchName, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 15, Key = Cx.ItLastCommitSha, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 14, Key = Cx.ItLastCommitDate, DefaultValue = "", ValueDataTypeId=(int)ADataType.DateTime, EditorTypeId=(int)AEditorType.Date },
          new() {Rank = 13, Key = Cx.ItLastCommitMessage, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() {Rank = 12, Key = Cx.ItLastCommitAuthor, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String }          
        }
      },
//    { AItemType.GitFolderModel, new List<ItemPropertyDefault>() { } },
//    { AItemType.GitFileModel, new List<ItemPropertyDefault>() { } },      
      #endregion

      #region Survey 
      { AItemType.SurveyModel, new List<ItemPropertyDefault>()  {
          new() {Rank = 6, Key = Cx.ItVersion, DefaultValue = "1.0", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 8, Key = Cx.ItStatus, DefaultValue = AItemType.SurveyDraftState.AsIntString(),  ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.SurveyStatus, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 10, Key = Cx.ItReferenceItem, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Reference },
      } },
      { AItemType.QuestionModel, new List<ItemPropertyDefault>()  {
          new() { Rank = 2, Key = Cx.ItNumber, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() { Rank = 4, Key = Cx.ItQuestion, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() { Rank = 8, Key = Cx.ItType, DefaultValue = AItemType.QuestionSingleChoice.AsIntString(),  ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.QuestionTypes, EditorTypeId=(int)AEditorType.LookupType },
          new() { Rank = 12, Key = Cx.ItRequired, DefaultValue = "1", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
      } },
      { AItemType.OptionModel, new List<ItemPropertyDefault>()  {
          new() { Rank = 2, Key = Cx.ItCode, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() { Rank = 4, Key = Cx.ItOption, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() { Rank = 6, Key = Cx.ItScore, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
          new() { Rank = 8, Key = Cx.ItNextQuestion, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.QuestionModel, EditorTypeId=(int)AEditorType.LookupType },
          new() { Rank = 10, Key = Cx.ItEndsSurvey, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Boolean, EditorTypeId=(int)AEditorType.Boolean },
      } },
      { AItemType.SubmissionModel, new List<ItemPropertyDefault>()  {
          new() { Rank = 2, Key = Cx.ItSurvey, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.SurveyModel, EditorTypeId=(int)AEditorType.LookupType },
          new() { Rank = 6, Key = Cx.ItStatus, DefaultValue = AItemType.SubmissionInProgress.AsIntString(),  ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.SubmissionStatus, EditorTypeId=(int)AEditorType.LookupType },
          new() { Rank = 8, Key = Cx.ItWaitingOn, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.QuestionModel, EditorTypeId=(int)AEditorType.LookupType },
          new() { Rank = 9, Key = Cx.ItTodoItem, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TodoModel, EditorTypeId=(int)AEditorType.LookupType },
          new() { Rank = 10, Key = Cx.ItAddedBy, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
      } },
      { AItemType.ResponseModel, new List<ItemPropertyDefault>()  {
          new() { Rank = 2, Key = Cx.ItNumber, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() { Rank = 4, Key = Cx.ItQuestion, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.QuestionModel, EditorTypeId=(int)AEditorType.LookupType },
          new() { Rank = 6, Key = Cx.ItOption, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.OptionModel, EditorTypeId=(int)AEditorType.LookupType },
          new() { Rank = 7, Key = Cx.ItResponse, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
          new() { Rank = 10, Key = Cx.ItAddedBy, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
      } },
      #endregion

      #region Pattern makers      
      { AItemType.PatternOptionModel, new List<ItemPropertyDefault>() {        
          new() {Rank = 3, Key = Cx.ItIssuedCount, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },        
        }
      },
      { AItemType.PatternDrawModel, new List<ItemPropertyDefault>() {          
          new() {Rank = 700003, Key = Cx.ItTodoItem,  DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.TodoModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 700005, Key = Cx.ItAddedBy, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 700007, Key = Cx.ItDrawStatus,  DefaultValue = AItemType.DrawIssued.AsIntString(), ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.DrawStatus, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 700008, Key = Cx.ItReplacedBy, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, ReferenceItemTypeId=(int)AItemType.PatternDrawModel, EditorTypeId=(int)AEditorType.LookupType },
          new() {Rank = 700009, Key = Cx.ItProduced, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Reference },          
        }
      },
      #endregion

      #region Pdf files
      { AItemType.PdfModel, new List<ItemPropertyDefault>() {
          new() {Rank = 10, Key = Cx.ItAuthors, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 9, Key = Cx.ItYear, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
          new() {Rank = 8, Key = Cx.ItSourceUrl, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 7, Key = Cx.ItSourceDoc, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Reference },
          new() {Rank = 6, Key = Cx.ItPageCount, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
          new() {Rank = 5, Key = Cx.ItSha256, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
        }
      },
      { AItemType.PdfPageModel, new List<ItemPropertyDefault>() {
          new() {Rank = 10, Key = Cx.ItSourceDoc, DefaultValue = "", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Reference },
          new() {Rank = 9, Key = Cx.ItKind, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.String },
          new() {Rank = 8, Key = Cx.ItPictureCount, DefaultValue = "0", ValueDataTypeId=(int)ADataType.Int, EditorTypeId=(int)AEditorType.Integer },
          new() {Rank = 7, Key = Cx.ItNotes, DefaultValue = "", ValueDataTypeId=(int)ADataType.String, EditorTypeId=(int)AEditorType.Memo },
        }
      },
      #endregion

    };
  }
}
