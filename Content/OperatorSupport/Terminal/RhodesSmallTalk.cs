using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ArknightsMod.Content.OperatorSupport;

// A request can return text only. No tools, actions, or cross-provider fallback.
internal static class RhodesSmallTalk
{
    internal sealed record Branch(string Line, string A, string B, string ReplyA, string ReplyB);
    internal sealed record Turn(string Doctor, string Operator);
    internal sealed record Result(Branch Dialogue = null, string Error = null);

    private const string Model = "deepseek-flash";
    private const string Root = "https://api.deepseek.com/";
    private static readonly HttpClient Client = new(new HttpClientHandler
    {
        AllowAutoRedirect = false, UseCookies = false
    }) { Timeout = TimeSpan.FromSeconds(35), MaxResponseContentBufferSize = 65536 };

    internal static bool ValidKey(string key) => key is { Length: >= 12 and <= 256 } &&
        key.StartsWith("sk-", StringComparison.Ordinal) && key.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    internal static bool LooksSecret(string text) => text.Contains("sk-", StringComparison.OrdinalIgnoreCase) ||
        text.Contains("Bearer ", StringComparison.OrdinalIgnoreCase);

    internal static Task<Result> Test(string key, CancellationToken cancel) => Send(key, null, false, cancel);

    internal static Task<Result> Request(string key, string context, bool chinese, Turn[] recent, string question,
        CancellationToken cancel)
    {
        if (LooksSecret(question)) return Task.FromResult(new Result(Error: "AiSecret"));
        string prompt = chinese
            ? "你是明日方舟罗德岛本舰上的干员，博士在与你交谈。按照干员的身份、性格、信赖和所处环境，用中文自然回应博士最新的话。若没有提问，聊一件具体的生活小事。recent 是近期对话，勿重复。只说台词，不要说话人标签、旁白、任务或奖励。只输出 JSON 对象，固定五个字符串字段。line 是干员本轮的话。a、b 是博士接下来可以问干员的两个不同的问题，问号结尾，分别不超过12个字。replyA、replyB 是干员对应的两个不同回答。干员每句不超过36字。"
            : "You are the indicated Arknights operator aboard Rhodes Island. Respond in character in English to the Doctor’s latest message, considering the setting, trust and recent conversation. If no question, open with an everyday detail. Dialogue only, no speaker labels, tasks or rewards. Output only a JSON object with five strings. line is your reply. a and b are two different follow-up questions from the Doctor to you, each under 25 characters ending in ?. replyA and replyB are your distinct answers. Keep operator lines under 85 characters.";
        prompt += "\nJSON: {\"line\":\"...\",\"a\":\"...?\",\"b\":\"...?\",\"replyA\":\"...\",\"replyB\":\"...\"}. No markup, line breaks or emoji.";
        string json = JsonSerializer.Serialize(new
        {
            model = Model, max_tokens = 560, stream = false,
            thinking = new { type = "disabled" },
            messages = new[] {
                new { role = "system", content = prompt },
                new { role = "user", content = JsonSerializer.Serialize(new { context, recent, question }) }
            },
            response_format = new { type = "json_object" }
        });
        return Send(key, json, chinese, cancel);
    }

    private static async Task<Result> Send(string key, string json, bool chinese, CancellationToken cancel)
    {
        if (!ValidKey(key)) return new(Error: "AiBadKey");
        try
        {
            bool test = json == null;
            using var request = new HttpRequestMessage(test ? HttpMethod.Get : HttpMethod.Post,
                Root + (test ? "models" : "chat/completions"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            if (!test) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            using var reply = await Client.SendAsync(request, cancel).ConfigureAwait(false);
            if (!reply.IsSuccessStatusCode)
                return new(Error: (int)reply.StatusCode switch
                {
                    401 or 403 => "AiRejected", 402 => "AiBalance", 429 => "AiBusy",
                    400 or 422 => "AiInvalid", _ => "AiNetwork"
                });

            using var doc = JsonDocument.Parse(await reply.Content.ReadAsStringAsync(cancel).ConfigureAwait(false));
            if (test)
                return doc.RootElement.GetProperty("data").EnumerateArray().Any(m => m.GetProperty("id").GetString() == Model)
                    ? new() : new(Error: "AiUnavailable");
            var choice = doc.RootElement.GetProperty("choices")[0];
            if (choice.TryGetProperty("finish_reason", out var reason) && reason.GetString() != "stop")
                return new(Error: "AiFormat");
            string text = choice.GetProperty("message").GetProperty("content").GetString();
            if (string.IsNullOrWhiteSpace(text)) return new(Error: "AiFormat");
            using var content = JsonDocument.Parse(text);
            string Read(string name, int limit)
            {
                if (!content.RootElement.TryGetProperty(name, out var field) || field.ValueKind != JsonValueKind.String)
                    return null;
                string value = field.GetString()?.Trim();
                if (string.IsNullOrEmpty(value) || value.Length > limit || LooksSecret(value) ||
                    value.Any(c => char.IsControl(c) || char.IsSurrogate(c) || c is '[' or ']' or '<' or '>'))
                    return null;
                return value;
            }
            int length = chinese ? 58 : 124;
            var result = new Branch(Read("line", length), Read("a", chinese ? 20 : 40),
                Read("b", chinese ? 20 : 40), Read("replyA", length), Read("replyB", length));
            if (result is not { Line: not null, A: not null, B: not null, ReplyA: not null, ReplyB: not null } ||
                result.A == result.B || result.ReplyA == result.ReplyB) return new(Error: "AiFormat");
            return new(result);
        }
        catch (OperationCanceledException) { return new(Error: "AiTimeout"); }
        catch (HttpRequestException) { return new(Error: "AiNetwork"); }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or
            System.Collections.Generic.KeyNotFoundException or IndexOutOfRangeException)
        {
            return new(Error: "AiFormat");
        }
    }
}
