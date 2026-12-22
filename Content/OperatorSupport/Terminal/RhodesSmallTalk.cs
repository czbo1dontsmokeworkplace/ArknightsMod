using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ArknightsMod.Content.OperatorSupport;

// Only explicit clicks generate dialogue. Generated text cannot dispatch actions.
internal static class RhodesSmallTalk
{
    internal sealed record Branch(string Line, string A, string B, string ReplyA, string ReplyB);
    private static readonly HttpClient Local = new(new HttpClientHandler
    {
        AllowAutoRedirect = false, UseProxy = false, UseCookies = false
    }) { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = 65536 };

    internal static async Task<Branch> Request(string context, bool chinese, CancellationToken cancel)
    {
        try
        {
            string prompt = chinese
                ? "写明日方舟罗德岛的日常对话树。干员根据身份和当前环境主动聊一件生活小事。博士是听者。依次给出干员开场白，博士提问一，干员回答一，博士提问二，干员回答二。两个问题是博士问干员的，必须不同、以问号结尾、不超过12字。开场和回答各不超过32字。只写台词，不写人名标签、旁白或任务。范例：开场白「我给窗边的花换了盆。」提问一「那是什么花？」回答一「是上次带回来的雏菊。」提问二「要帮忙吗？」回答二「替我递一下水壶吧。」用全新的话题。"
                : "Write an everyday conversation between an operator and the Doctor on the landship. The operator opens. Two alternative questions from the Doctor, each followed by the operator’s answer. Questions must end in ? and be under 24 characters. Other lines under 80 characters. Dialogue only, no speaker names, rewards or tasks.";
            string[] keys = chinese
                ? ["干员开场白", "博士提问一", "干员回答一", "博士提问二", "干员回答二"]
                : ["greeting", "doctorQuestionA", "operatorReplyA", "doctorQuestionB", "operatorReplyB"];
            var schema = new { type = "object", properties = keys.ToDictionary(k => k, k => new { type = "string" }),
                required = keys, additionalProperties = false };
            string json = JsonSerializer.Serialize(new
            {
                model = "deepseek-local", max_tokens = 560, temperature = .48, stream = false,
                reasoning_budget = 0,
                messages = new[] { new { role = "system", content = prompt }, new { role = "user", content = context } },
                response_format = new { type = "json_schema", json_schema = new { name = "chat", strict = true, schema } }
            });
            using var body = new StringContent(json, Encoding.UTF8, "application/json");
            using var reply = await Local.PostAsync("http://127.0.0.1:18085/v1/chat/completions", body, cancel).ConfigureAwait(false);
            if (!reply.IsSuccessStatusCode) return null;
            using var envelope = JsonDocument.Parse(await reply.Content.ReadAsStringAsync(cancel).ConfigureAwait(false));
            string text = envelope.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            if (string.IsNullOrWhiteSpace(text)) return null;
            int cut = text.LastIndexOf("</think>", StringComparison.Ordinal);
            if (cut >= 0) text = text[(cut + 8)..];
            using var doc = JsonDocument.Parse(text);
            string Read(string key, int limit)
            {
                string value = doc.RootElement.GetProperty(key).GetString()?.Trim();
                if (string.IsNullOrEmpty(value) || value.Length > limit ||
                    value.Any(c => char.IsControl(c) || char.IsSurrogate(c) || c is '[' or ']' or '<' or '>'))
                    throw new JsonException();
                return value;
            }
            int length = chinese ? 49 : 110;
            var result = new Branch(Read(keys[0], length), Read(keys[1], chinese ? 16 : 32),
                Read(keys[3], chinese ? 16 : 32), Read(keys[2], length), Read(keys[4], length));
            bool Question(string q) => q.Length > 2 && q[^1] is '?' or '？' && !q.Contains("博士") && !q.Contains('：');
            return Question(result.A) && Question(result.B) && result.A != result.B && result.Line.Length > 3 &&
                !result.Line.Contains('：') && result.ReplyA != result.ReplyB ? result : null;
        }
        catch (Exception ex) when (ex is OperationCanceledException or HttpRequestException or JsonException
            or InvalidOperationException or System.Collections.Generic.KeyNotFoundException or IndexOutOfRangeException)
        {
            return null;
        }
    }
}
