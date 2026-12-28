using System.Text.Json;
using System.Text.Json.Serialization;
using nzart_quiz.Models;

namespace nzart_quiz.Services;

/// <summary>
/// Reads and validates the NZART question bank JSON, producing a flat,
/// globally-keyed list of <see cref="Question"/> plus topic metadata.
/// </summary>
public static class QuestionBankLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Thrown when the source data is missing or structurally invalid.</summary>
    public sealed class QuestionBankException(string message) : Exception(message);

    public static QuestionBank Load(string path)
    {
        if (!File.Exists(path))
            throw new QuestionBankException($"Question bank not found: {path}");

        Root? root;
        try
        {
            using var stream = File.OpenRead(path);
            root = JsonSerializer.Deserialize<Root>(stream, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new QuestionBankException($"Could not parse '{path}': {ex.Message}");
        }

        if (root?.QuestionBank is null || root.QuestionBank.Count == 0)
            throw new QuestionBankException($"'{path}' contains no topics.");

        var questions = new List<Question>();
        var topics = new List<Topic>();
        var seenQids = new HashSet<string>(StringComparer.Ordinal);

        foreach (var topic in root.QuestionBank)
        {
            if (string.IsNullOrWhiteSpace(topic.Slug) || string.IsNullOrWhiteSpace(topic.Topic))
                throw new QuestionBankException("A topic is missing its 'slug' or 'topic'.");

            var setCount = topic.QuestionSet?.Count ?? 0;
            topics.Add(new Topic
            {
                Id = topic.Id,
                Name = topic.Topic,
                Slug = topic.Slug,
                QuestionCount = setCount,
                Weight = topic.Weight,
            });

            if (topic.QuestionSet is null)
                continue;

            foreach (var q in topic.QuestionSet)
            {
                if (q.Choices is null || q.Choices.Count < 2)
                    throw new QuestionBankException(
                        $"Question {topic.Slug}-{q.Id} must have at least two choices.");

                if (q.Answer < 1 || q.Answer > q.Choices.Count)
                    throw new QuestionBankException(
                        $"Question {topic.Slug}-{q.Id} has answer {q.Answer} outside 1..{q.Choices.Count}.");

                if (string.IsNullOrWhiteSpace(q.Question))
                    throw new QuestionBankException($"Question {topic.Slug}-{q.Id} has no text.");

                var qid = $"{topic.Slug}-{q.Id}";
                if (!seenQids.Add(qid))
                    throw new QuestionBankException($"Duplicate question id '{qid}'.");

                questions.Add(new Question
                {
                    Qid = qid,
                    TopicId = topic.Id,
                    TopicName = topic.Topic,
                    TopicSlug = topic.Slug,
                    LocalId = q.Id,
                    Img = string.IsNullOrWhiteSpace(q.Img) ? null : q.Img,
                    Prompt = q.Question,
                    Choices = q.Choices,
                    Answer = q.Answer,
                });
            }
        }

        if (questions.Count == 0)
            throw new QuestionBankException($"'{path}' contains no questions.");

        return new QuestionBank
        {
            SourcePath = path,
            Topics = topics,
            Questions = questions,
        };
    }

    // --- DTOs mirroring the JSON shape ------------------------------------

    private sealed class Root
    {
        [JsonPropertyName("questionBank")]
        public List<TopicDto>? QuestionBank { get; set; }
    }

    private sealed class TopicDto
    {
        public int Id { get; set; }
        public string Topic { get; set; } = "";
        public string Slug { get; set; } = "";
        public List<QuestionDto>? QuestionSet { get; set; }
        public int Count { get; set; }
        public int Weight { get; set; }
    }

    private sealed class QuestionDto
    {
        public int Id { get; set; }
        public string? Img { get; set; }
        public string Question { get; set; } = "";
        public List<string>? Choices { get; set; }
        public int Answer { get; set; }
    }
}
