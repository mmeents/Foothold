using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;

namespace Foothold.Core.Handlers.Surveys {

  /// <summary>Counts what was answered. Works at any time: a draft shows its questions, and an open survey what is in so far.</summary>
  /// <remarks>
  /// While a survey is open an agent only gets the questions and its own answers, without the scores. It may still have to
  /// take the survey, and what others said would rub off.
  /// </remarks>
  /// <param name="ForApp">For the owner: everything at any time, with whole texts as far as the Html tab can hold them.</param>
  /// <param name="TodoId">The todo whose answers are the agent's own.</param>
  public record GetSurveyResultsQuery(int SurveyId, bool ForApp = false, int TodoId = 0) : IMcpRequest, IRequest<SurveyResultsDto>;

  /// <param name="Partial">It is still open, so there can be more.</param>
  /// <param name="Scores">Highest first. Null when no option has a score.</param>
  public record SurveyResultsDto(int SurveyId, string Name, string Version, string Status, bool Partial, SubmissionCountsDto Submissions,
    IReadOnlyList<QuestionResultDto> Questions, IReadOnlyList<SubmissionScoreDto>? Scores, string? Note);

  /// <param name="KnockedOut">Ended by an option that ends the survey. Counted in Completed too.</param>
  /// <param name="Invalid">Their answers are left out of everything.</param>
  public record SubmissionCountsDto(int Total, int InProgress, int Completed, int Abandoned, int Invalid, int KnockedOut);

  /// <param name="Reached">Answered and skipped: what a percentage should be of, because branches pass questions by.</param>
  /// <param name="Texts">Open answers, and why an option was chosen.</param>
  public record QuestionResultDto(int Id, string Number, string Type, bool Required, string Text, int Reached, int Answered, int Skipped,
    IReadOnlyList<OptionResultDto>? Options, IReadOnlyList<SurveyTextDto>? Texts);

  /// <param name="Score">Null when it isn't told, while the survey is open.</param>
  public record OptionResultDto(string Code, string Text, int? Score, int? NextQuestionId, bool? EndsSurvey, int Count, IReadOnlyDictionary<string, int>? ByModel);

  /// <param name="Code">The option it explains. Null for an open answer.</param>
  public record SurveyTextDto(int ResponseId, string AddedBy, string? Code, string Text);

  public record SubmissionScoreDto(int SubmissionId, string AddedBy, int Total, string Status);

  public class GetSurveyResultsQueryHandler(FootholdDb context) : IRequestHandler<GetSurveyResultsQuery, SurveyResultsDto> {
    private static readonly int[] TextLengths = [1000, 300, 100, 0];
    private static readonly int[] AppTextLengths = [int.MaxValue, 10_000, .. TextLengths];

    public async Task<SurveyResultsDto> Handle(GetSurveyResultsQuery request, CancellationToken cancellationToken) {
      var survey = await context.LoadPart(request.SurveyId, AItemType.SurveyModel, cancellationToken);
      var questions = await context.SurveyParts(survey.Id, AItemType.QuestionModel, cancellationToken);
      var options = await context.SurveyParts(survey.Id, AItemType.OptionModel, cancellationToken);
      var submissions = await context.SurveyParts(survey.Id, AItemType.SubmissionModel, cancellationToken);
      var onlyOwn = !request.ForApp && survey.Status() == AItemType.SurveyOpenState;
      var valid = submissions.Where(s => s.Status() != AItemType.SubmissionInvalid && (!onlyOwn || s.PropInt(Cx.ItTodoItem) == request.TodoId)).ToDictionary(s => s.Id);
      var responses = (await context.SurveyParts(survey.Id, AItemType.ResponseModel, cancellationToken)).Where(r => valid.ContainsKey(r.ParentId ?? 0)).ToList();

      var optionById = options.ToDictionary(o => o.Id);
      Item? OptionOf(Item response) => optionById.GetValueOrDefault(response.PropInt(Cx.ItOption));
      var bySubmission = responses.ToLookup(r => r.ParentId!.Value);
      var byQuestion = responses.ToLookup(r => r.PropInt(Cx.ItQuestion));
      bool IsKnockedOut(Item submission) => bySubmission[submission.Id].Any(r => OptionOf(r)?.Prop(Cx.ItEndsSurvey).AsBoolean() == true);
      int Count(AItemType status) => submissions.Count(s => s.Status() == status);

      var counts = new SubmissionCountsDto(submissions.Count, Count(AItemType.SubmissionInProgress), Count(AItemType.SubmissionCompleted),
        Count(AItemType.SubmissionAbandoned), Count(AItemType.SubmissionInvalid), valid.Values.Count(IsKnockedOut));

      var scores = onlyOwn || options.All(o => o.PropInt(Cx.ItScore) == 0) ? null : valid.Values
        .Select(s => new SubmissionScoreDto(s.Id, AddedBy(s), bySubmission[s.Id].Sum(r => OptionOf(r)?.PropInt(Cx.ItScore) ?? 0),
          IsKnockedOut(s) ? "KnockedOut" : s.Status().ToString().Replace("Submission", "")))
        .OrderByDescending(s => s.Total).ThenBy(s => s.SubmissionId).ToList();

      SurveyResultsDto Results(int textLength, string? note) => new(survey.Id, survey.Name, survey.Prop(Cx.ItVersion),
        survey.Status().ToString().Replace("Survey", "").Replace("State", ""), survey.Status() == AItemType.SurveyOpenState, counts,
        questions.Select(q => ResultOf(q, byQuestion[q.Id].ToList(), textLength)).ToList(), scores, note);

      QuestionResultDto ResultOf(Item question, List<Item> answers, int textLength) {
        var skipped = answers.Count(r => r.PropInt(Cx.ItOption) == 0 && r.Prop(Cx.ItResponse).Length == 0);
        var texts = answers.Where(r => textLength > 0 && r.Prop(Cx.ItResponse).Length > 0)
          .Select(r => new SurveyTextDto(r.Id, AddedBy(r), OptionOf(r)?.Prop(Cx.ItCode), r.Prop(Cx.ItResponse).Clip(textLength))).ToList();
        var chosen = question.IsOpenEnded() ? null : options.Where(o => o.ParentId == question.Id).Select(o => {
          var by = answers.Where(r => r.PropInt(Cx.ItOption) == o.Id).GroupBy(AddedBy).ToDictionary(g => g.Key, g => g.Count());
          var next = o.PropInt(Cx.ItNextQuestion);
          return new OptionResultDto(o.Prop(Cx.ItCode), o.Prop(Cx.ItOption), onlyOwn ? null : o.PropInt(Cx.ItScore), next == 0 ? null : next,
            o.Prop(Cx.ItEndsSurvey).AsBoolean() ? true : null, by.Values.Sum(), by.Count == 0 ? null : by);
        }).ToList();
        return new QuestionResultDto(question.Id, question.Prop(Cx.ItNumber), question.IsOpenEnded() ? "OpenEnded" : "Choice",
          question.Prop(Cx.ItRequired).AsBoolean(), question.Prop(Cx.ItQuestion), answers.Count, answers.Count - skipped, skipped,
          chosen, texts.Count == 0 ? null : texts);
      }

      // Many models with a lot to say don't fit one response. The counts matter most, so the texts get shorter.
      var longest = responses.Select(r => r.Prop(Cx.ItResponse).Length).DefaultIfEmpty().Max();
      SurveyResultsDto results = null!;
      var limit = request.ForApp ? ItemHtml.MaxChars : Cx.resultMcpMaxCharLength;
      foreach (var length in request.ForApp ? AppTextLengths : TextLengths) {
        var cut = longest <= length ? null
          : length == 0 ? $"The texts are left out, because there are too many. They are in the responses below each submission: {CmdExts.CmdGetItem} reads them."
          : $"Texts are cut at {length} characters. {CmdExts.CmdGetItem} with the ResponseId has all of one.";
        var own = onlyOwn ? "The survey is still open, so this only has the questions and your own answers. Everyone's answers and the scores are here once it is closed." : null;
        results = Results(length, own == null ? cut : cut == null ? own : $"{own} {cut}");
        if (results.McpLength() <= limit) break;
      }
      return results;
    }

    private static string AddedBy(Item row) => row.Prop(Cx.ItAddedBy) is { Length: > 0 } name ? name : "unknown";
  }
}
