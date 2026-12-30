using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {

  /// <summary>What everything about surveys shares, and patterns in part. Questions and options are in the order of their Rank.</summary>
  internal static class SurveyRowExt {
    private const int NameLength = 80;

    /// <summary>A row with its properties, or an error when it isn't there or is something else.</summary>
    internal static async Task<Item> LoadPart(this FootholdDb context, int itemId, AItemType type, CancellationToken cancellationToken) =>
      await context.Items.Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == itemId && i.ItemTypeId == (int)type && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"There is no {WordFor(type)} with id {itemId}.");

    // PatternDrawModel is a draw, and PatternModel a pattern.
    private static string WordFor(AItemType type) {
      var word = type.ToString().Replace("Model", "").ToLowerInvariant();
      return word.StartsWith("pattern") && word.Length > "pattern".Length ? word["pattern".Length..] : word;
    }

    /// <summary>All of a survey's questions, submissions, options or responses in one query. For reading only.</summary>
    internal static Task<List<Item>> SurveyParts(this FootholdDb context, int surveyId, AItemType type, CancellationToken cancellationToken) {
      var items = context.Items.AsNoTracking().Include(i => i.Properties).Where(i => i.ItemTypeId == (int)type && !i.IsArchived);
      items = type is AItemType.OptionModel or AItemType.ResponseModel
        ? items.Where(i => i.Parent!.ParentId == surveyId && !i.Parent.IsArchived)
        : items.Where(i => i.ParentId == surveyId);
      return items.OrderBy(i => i.Rank).ThenBy(i => i.Id).ToListAsync(cancellationToken);
    }

    /// <summary>Until the transaction ends, whoever else asks for this row waits.</summary>
    internal static Task LockRow(this FootholdDb context, int itemId, CancellationToken cancellationToken) =>
      context.Items.FromSql($"SELECT * FROM Items WITH (UPDLOCK) WHERE Id = {itemId}").AsNoTracking().ToListAsync(cancellationToken);

    internal static AItemType Status(this Item row) => (AItemType)row.PropInt(Cx.ItStatus);

    internal static bool IsOpenEnded(this Item question) => question.PropInt(Cx.ItType) == (int)AItemType.QuestionOpenEnded;

    /// <summary>How a question is called in a message.</summary>
    internal static string Label(this Item question) => question.Prop(Cx.ItNumber) is { Length: > 0 } number ? number : question.Name;

    /// <summary>One line, short enough for the tree.</summary>
    internal static string AsItemName(this string text) =>
      string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Clip(NameLength);

    /// <summary>The app's text boxes need \r\n.</summary>
    internal static string AsMemo(this string text) => TextFileWriter.ToLf(text.Trim()).Replace("\n", Environment.NewLine);

    /// <summary>
    /// What comes after a question, or null at the end. Branches only go forward: one that went back would ask a question
    /// twice, and could go round for ever.
    /// </summary>
    internal static Item? NextQuestion(this List<Item> questions, int questionId, Item? option) {
      if (option != null && option.Prop(Cx.ItEndsSurvey).AsBoolean()) return null;
      var index = questions.FindIndex(q => q.Id == questionId);
      var branch = option == null ? -1 : questions.FindIndex(q => q.Id == option.PropInt(Cx.ItNextQuestion));
      var next = branch > index ? branch : index + 1;
      return next < questions.Count ? questions[next] : null;
    }

    /// <summary>Everything that would leave someone stuck in the middle of it. The owner can edit parts by hand, so it checks all of them.</summary>
    internal static List<string> SurveyProblems(this List<Item> questions, List<Item> options) {
      var problems = new List<string>();
      if (questions.Count == 0) problems.Add("It has no questions.");
      foreach (var (index, question) in questions.Index()) {
        var name = $"Question {question.Label()} ({question.Id})";
        if (string.IsNullOrWhiteSpace(question.Prop(Cx.ItQuestion))) problems.Add($"{name} has no text.");
        if (question.IsOpenEnded()) continue;
        var own = options.Where(o => o.ParentId == question.Id).ToList();
        if (own.Count == 0) problems.Add($"{name} has no options.");
        if (own.Any(o => string.IsNullOrWhiteSpace(o.Prop(Cx.ItCode)))) problems.Add($"{name} has an option without a {Cx.ItCode}.");
        foreach (var twice in own.GroupBy(o => o.Prop(Cx.ItCode).Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Key.Length > 0 && g.Count() > 1))
          problems.Add($"{name} has {twice.Count()} options with code {twice.Key}.");
        foreach (var option in own) {
          var target = option.PropInt(Cx.ItNextQuestion);
          if (target != 0 && questions.FindIndex(q => q.Id == target) <= index)
            problems.Add($"{name}: option {option.Prop(Cx.ItCode)} goes to {target}, which is not a later question of this survey.");
        }
      }
      return problems;
    }
  }
}
