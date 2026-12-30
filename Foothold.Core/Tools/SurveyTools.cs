using Foothold.Core.Entities;
using Foothold.Core.Service;
using MCPSharp;
using System.ComponentModel;

namespace Foothold.Core.Tools {

  /// <summary>
  /// Making surveys and taking them. Which of these an agent gets is up to its desk's role: one that only takes surveys
  /// needs addSubmission, addAnswer and skipAnswer.
  /// </summary>
  public class SurveyTools {
    private static ISummaryToolsHandler GetTools() => DiBridgeService.GetService<ISummaryToolsHandler>();

    [McpTool(CmdExts.CmdAddSurvey, CmdExts.CmdAddSurveyDesc)]
    public static async Task<string> AddSurvey(
      [Description("Item id of the project folder or folder to put it in")] int folderId,
      [Description("Name of the survey")] string name,
      [Description("Version, empty for 1.0")] string version = "",
      [Description("Item id of what the survey is about, 0 for none. Whoever takes it gets to read this")] int refItemId = 0
    ) => await GetTools().AddSurvey(folderId, name, version, refItemId);

    [McpTool(CmdExts.CmdAddQuestion, CmdExts.CmdAddQuestionDesc)]
    public static async Task<string> AddQuestion(
      [Description("Item id of the survey")] int surveyId,
      [Description("71 to pick one option, 73 for an open answer")] int questionTypeId,
      [Description("The question")] string text,
      [Description("True when it may be skipped. Left out, it has to be answered")] bool optional = false,     // MCPSharp gives false for one that is left out, whatever the default says
      [Description("Number to show, empty for the next one")] string number = ""
    ) => await GetTools().AddQuestion(surveyId, questionTypeId, text, !optional, number);

    [McpTool(CmdExts.CmdAddQuestionOption, CmdExts.CmdAddQuestionOptionDesc)]
    public static async Task<string> AddQuestionOption(
      [Description("Item id of the question")] int questionId,
      [Description("What the option says")] string text,
      [Description("Short code that is given as the answer, empty for the next letter")] string code = "",
      [Description("Points for picking it")] int score = 0,
      [Description("Item id of a later question to go to instead of the next one, 0 for none")] int nextQuestionId = 0,
      [Description("True when picking it ends the survey")] bool endsSurvey = false
    ) => await GetTools().AddQuestionOption(questionId, text, code, score, nextQuestionId, endsSurvey);

    [McpTool(CmdExts.CmdOpenSurvey, CmdExts.CmdOpenSurveyDesc)]
    public static async Task<string> OpenSurvey(
      [Description("Item id of the survey")] int surveyId
    ) => await GetTools().OpenSurvey(surveyId);

    [McpTool(CmdExts.CmdCloseSurvey, CmdExts.CmdCloseSurveyDesc)]
    public static async Task<string> CloseSurvey(
      [Description("Item id of the survey")] int surveyId
    ) => await GetTools().CloseSurvey(surveyId);

    [McpTool(CmdExts.CmdSurveyResults, CmdExts.CmdSurveyResultsDesc)]
    public static async Task<string> SurveyResults(
      [Description("Item id of the survey")] int surveyId
    ) => await GetTools().SurveyResults(surveyId);

    [McpTool(CmdExts.CmdAddSubmission, CmdExts.CmdAddSubmissionDesc)]
    public static async Task<string> AddSubmission(
      [Description("Item id of the survey")] int surveyId
    ) => await GetTools().AddSubmission(surveyId);

    [McpTool(CmdExts.CmdAddAnswer, CmdExts.CmdAddAnswerDesc)]
    public static async Task<string> AddAnswer(
      [Description("SubmissionId from addSubmission")] int submissionId,
      [Description("Id of the question that you answer")] int questionId,
      [Description("For a choice: the code of the option. Empty for an open question")] string code = "",
      [Description("For an open question: your answer. For a choice it can say why")] string text = ""
    ) => await GetTools().AddAnswer(submissionId, questionId, code, text);

    [McpTool(CmdExts.CmdSkipAnswer, CmdExts.CmdSkipAnswerDesc)]
    public static async Task<string> SkipAnswer(
      [Description("SubmissionId from addSubmission")] int submissionId,
      [Description("Id of the question that you skip")] int questionId
    ) => await GetTools().SkipAnswer(submissionId, questionId);
  }
}
