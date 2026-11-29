// BCL-only Status Hub agent client.
//
// The public surface returns typed Task results and catches transport, JSON,
// process, and lifecycle errors. The client is suitable for netstandard2.0,
// net8.0, and loose-source Unity use. It never logs or includes ingest/session
// credentials in errors.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StatusHub
{
    public static class StatusHubProtocol
    {
        public const string DefaultBaseUrl = "";
        public const string HealthPath = "/health";
        public const string SessionsPath = "/api/agent/sessions";
        public const string AgentIngestTokenHeader = "x-agent-ingest-token";
        public const string SessionKeyHeader = "x-session-key";
        public const string OldestSequenceHeader = "x-status-hub-oldest-sequence";
        public const int PrivateEmissionVersion = 2;

        public const int MaxBodyBytes = 64 * 1024;
        public const int MaxResponseBytes = 512 * 1024;
        public const int MaxEvents = 5000;
        public const int MaxSessions = 256;
        public const int MaxQuestionsPerSession = 100;
        public const int MaxEvidenceItems = 8;
        public const int MaxNextGates = 8;
        public const int MaxWorktrees = 128;
        public const int MaxProgressSteps = 10000;
        public const int AgentMaxAttempts = 60;
        public const int AgentWindowSeconds = 60;
        public const int ClientRequestsPerMinute = 50;
        public const int SessionKeyLength = 64;
        public const int TitleMax = 160;
        public const int RepositoryMax = 240;
        public const int BranchMax = 160;
        public const int SummaryMax = 2000;
        public const int AssumptionMax = 1600;
        public const int VerifiedBaselineMax = 400;
        public const int MachineMax = 160;
        public const int EvidenceLabelMax = 160;
        public const int EvidenceUrlMax = 800;
        public const int NextGateMax = 240;
        public const int WorktreePathMax = 600;
        public const int WorktreeBranchMax = 240;
        public const int WorktreeCommitMax = 64;
        public const int StepMax = 240;
        public const int QuestionIdMax = 80;
        public const int QuestionPromptMax = 1000;
        public const int QuestionDetailMax = 1200;
        public const int QuestionOptionsMax = 8;
        public const int OptionIdMax = 60;
        public const int OptionLabelMax = 160;
        public const int LowlevelTransportMax = 80;
        public const int LowlevelEndpointLabelMax = 160;
        public const int LowlevelVersionMax = 80;
        public const int LowlevelHeartbeatMax = 40;
        public const int LowlevelDiagnosticMax = 400;
        public const int LowlevelCountMax = 10000;
        public const int SessionKeyMin = 24;
    }

    public static class StatusHubEnums
    {
        public static readonly IReadOnlyList<string> SessionStatuses = new[] { "running", "waiting", "blocked", "landed", "failed" };
        public static readonly IReadOnlyList<string> TerminalStatuses = new[] { "landed", "failed", "waiting" };
        public static readonly IReadOnlyList<string> EvidenceStates = new[] { "pending", "running", "verified", "failed" };
        public static readonly IReadOnlyList<string> ProgressStates = new[] { "running", "waiting", "blocked", "completed" };
        public static readonly IReadOnlyList<string> LowlevelStates = new[] { "configured", "reachable", "unavailable", "stale" };
    }

    public sealed class StatusHubWarning
    {
        public string Field { get; private set; }
        public string Reason { get; private set; }

        public StatusHubWarning(string field, string reason)
        {
            Field = field ?? string.Empty;
            Reason = reason ?? string.Empty;
        }
    }

    public sealed class StatusHubResult<T>
    {
        public bool Ok { get; private set; }
        public string Code { get; private set; }
        public string Error { get; private set; }
        public int StatusCode { get; private set; }
        public T Data { get; private set; }
        public bool Degraded { get; private set; }
        public bool Coalesced { get; private set; }
        public bool AlreadyTerminal { get; private set; }
        public TimeSpan? RetryAfter { get; private set; }
        public long? OldestSequence { get; private set; }
        public IReadOnlyList<StatusHubWarning> Warnings { get; private set; }

        private StatusHubResult() { }

        internal static StatusHubResult<T> Success(T data, IList<StatusHubWarning> warnings = null, bool coalesced = false, bool alreadyTerminal = false)
        {
            return new StatusHubResult<T>
            {
                Ok = true,
                Code = string.Empty,
                Error = string.Empty,
                StatusCode = 200,
                Data = data,
                Coalesced = coalesced,
                AlreadyTerminal = alreadyTerminal,
                Warnings = CopyWarnings(warnings)
            };
        }

        internal static StatusHubResult<T> Failure(string code, string error, int statusCode = 0, bool degraded = false, IList<StatusHubWarning> warnings = null, TimeSpan? retryAfter = null, long? oldestSequence = null)
        {
            return new StatusHubResult<T>
            {
                Ok = false,
                Code = code ?? "FAILED",
                Error = error ?? "The Status Hub operation did not complete.",
                StatusCode = statusCode,
                Degraded = degraded,
                RetryAfter = retryAfter,
                OldestSequence = oldestSequence,
                Warnings = CopyWarnings(warnings)
            };
        }

        private static IReadOnlyList<StatusHubWarning> CopyWarnings(IList<StatusHubWarning> warnings)
        {
            return warnings == null ? (IReadOnlyList<StatusHubWarning>)new List<StatusHubWarning>() : new List<StatusHubWarning>(warnings);
        }
    }

    public sealed class StatusHubTransportRequest
    {
        public string Method { get; set; }
        public Uri Uri { get; set; }
        public string Body { get; set; }
        public IDictionary<string, string> Headers { get; private set; }
        public int MaxResponseBytes { get; set; }
        public TimeSpan Timeout { get; set; }

        public StatusHubTransportRequest()
        {
            Method = "GET";
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            MaxResponseBytes = StatusHubProtocol.MaxResponseBytes;
            Timeout = TimeSpan.FromSeconds(10);
        }
    }

    public sealed class StatusHubTransportResponse
    {
        public int StatusCode { get; private set; }
        public string Body { get; private set; }
        public IReadOnlyDictionary<string, string> Headers { get; private set; }

        public StatusHubTransportResponse(int statusCode, string body, IDictionary<string, string> headers = null)
        {
            StatusCode = statusCode;
            Body = body ?? string.Empty;
            Headers = headers == null
                ? (IReadOnlyDictionary<string, string>)new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase);
        }
    }

    public interface IStatusHubTransport
    {
        Task<StatusHubTransportResponse> SendAsync(StatusHubTransportRequest request, CancellationToken cancellationToken);
    }

    public sealed class HttpClientStatusHubTransport : IStatusHubTransport, IDisposable
    {
        private readonly HttpClient _client;
        private readonly bool _ownsClient;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        public HttpClientStatusHubTransport(HttpClient client = null)
        {
            _client = client ?? new HttpClient();
            _ownsClient = client == null;
        }

        public async Task<StatusHubTransportResponse> SendAsync(StatusHubTransportRequest request, CancellationToken cancellationToken)
        {
            if (request == null || request.Uri == null) throw new InvalidOperationException("A transport request is required.");
            using (HttpRequestMessage message = new HttpRequestMessage(new HttpMethod(request.Method ?? "GET"), request.Uri))
            {
                foreach (KeyValuePair<string, string> header in request.Headers)
                    message.Headers.TryAddWithoutValidation(header.Key, header.Value ?? string.Empty);
                if (request.Body != null)
                    message.Content = new StringContent(request.Body, Utf8, "application/json");
                using (HttpResponseMessage response = await _client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                {
                    byte[] bytes = await ReadBoundedAsync(await response.Content.ReadAsStreamAsync().ConfigureAwait(false), request.MaxResponseBytes, cancellationToken).ConfigureAwait(false);
                    string body = Utf8.GetString(bytes);
                    Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers)
                        headers[header.Key] = string.Join(",", header.Value);
                    foreach (KeyValuePair<string, IEnumerable<string>> header in response.Content.Headers)
                        if (!headers.ContainsKey(header.Key)) headers[header.Key] = string.Join(",", header.Value);
                    return new StatusHubTransportResponse((int)response.StatusCode, body, headers);
                }
            }
        }

        private static async Task<byte[]> ReadBoundedAsync(Stream stream, int maxBytes, CancellationToken cancellationToken)
        {
            if (stream == null) return new byte[0];
            using (MemoryStream output = new MemoryStream())
            {
                byte[] buffer = new byte[8192];
                int total = 0;
                while (true)
                {
                    int count = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false);
                    if (count == 0) break;
                    total += count;
                    if (total > maxBytes) throw new InvalidDataException("The Status Hub response exceeded its bounded size.");
                    output.Write(buffer, 0, count);
                }
                return output.ToArray();
            }
        }

        public void Dispose()
        {
            if (_ownsClient) _client.Dispose();
        }
    }

    public sealed class StatusHubClientOptions
    {
        public string SessionId { get; set; }
        private string _baseUrl;
        private bool _baseUrlWasSet;
        public string BaseUrl
        {
            get { return _baseUrl; }
            set { _baseUrl = value; _baseUrlWasSet = true; }
        }
        internal bool HasExplicitBaseUrl { get { return _baseUrlWasSet; } }
        public string IngestToken { get; set; }
        public string SessionKey { get; set; }
        public IStatusHubTransport Transport { get; set; }
        public Func<DateTimeOffset> Clock { get; set; }
        public Func<TimeSpan, CancellationToken, Task> DelayAsync { get; set; }
        public TimeSpan Timeout { get; set; }
        public TimeSpan CoalesceWindow { get; set; }
        public TimeSpan HeartbeatInterval { get; set; }
        public TimeSpan ProbeRetryInterval { get; set; }
        public TimeSpan FinishDeadline { get; set; }
        public int MaxSendAttempts { get; set; }
        public TimeSpan BackoffCap { get; set; }
        public int RequestsPerMinute { get; set; }
        public bool RegisterProcessExit { get; set; }

        public StatusHubClientOptions()
        {
            Timeout = TimeSpan.FromSeconds(10);
            CoalesceWindow = TimeSpan.FromSeconds(15);
            HeartbeatInterval = TimeSpan.FromMinutes(2);
            ProbeRetryInterval = TimeSpan.FromMinutes(1);
            FinishDeadline = TimeSpan.FromSeconds(3);
            MaxSendAttempts = 3;
            BackoffCap = TimeSpan.FromSeconds(60);
            RequestsPerMinute = 50;
            RegisterProcessExit = true;
        }

        internal StatusHubClientOptions CloneWithBaseUrl(string baseUrl)
        {
            return new StatusHubClientOptions
            {
                SessionId = SessionId,
                BaseUrl = baseUrl,
                IngestToken = IngestToken,
                SessionKey = SessionKey,
                Transport = Transport,
                Clock = Clock,
                DelayAsync = DelayAsync,
                Timeout = Timeout,
                CoalesceWindow = CoalesceWindow,
                HeartbeatInterval = HeartbeatInterval,
                ProbeRetryInterval = ProbeRetryInterval,
                FinishDeadline = FinishDeadline,
                MaxSendAttempts = MaxSendAttempts,
                BackoffCap = BackoffCap,
                RequestsPerMinute = RequestsPerMinute,
                RegisterProcessExit = RegisterProcessExit
            };
        }
    }

    public sealed class StatusHubEvidenceInput
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public string Url { get; set; }
        public string State { get; set; }
    }

    public sealed class StatusHubEvidence
    {
        public string Id { get; internal set; }
        public string Label { get; internal set; }
        public string Url { get; internal set; }
        public string State { get; internal set; }
    }

    public sealed class StatusHubWorktree
    {
        public string Path { get; set; }
        public string Branch { get; set; }
        public string Commit { get; set; }
        public long Bytes { get; set; }
        public bool Dirty { get; set; }
        public bool Incomplete { get; set; }
        public string IncompleteReason { get; set; }
    }

    public sealed class StatusHubProgressInput
    {
        public int? CompletedSteps { get; set; }
        public int? TotalSteps { get; set; }
        public double? Percent { get; set; }
        public string CurrentStep { get; set; }
        public string NextStep { get; set; }
        public string State { get; set; }
    }

    public sealed class StatusHubProgress
    {
        public int? CompletedSteps { get; internal set; }
        public int? TotalSteps { get; internal set; }
        public int Percent { get; internal set; }
        public string CurrentStep { get; internal set; }
        public string NextStep { get; internal set; }
        public string State { get; internal set; }
    }

    public sealed class StatusHubLowlevelInput
    {
        public string State { get; set; }
        public bool? CheapHeadless { get; set; }
        public string Transport { get; set; }
        public string EndpointLabel { get; set; }
        public string Version { get; set; }
        public string LastHeartbeat { get; set; }
        public int? HeadlessDesktopCount { get; set; }
        public int? HeadlessWindowCount { get; set; }
        public string Diagnostic { get; set; }
    }

    public sealed class StatusHubLowlevel
    {
        public string State { get; internal set; }
        public bool? CheapHeadless { get; internal set; }
        public string Transport { get; internal set; }
        public string EndpointLabel { get; internal set; }
        public string Version { get; internal set; }
        public string LastHeartbeat { get; internal set; }
        public int? HeadlessDesktopCount { get; internal set; }
        public int? HeadlessWindowCount { get; internal set; }
        public string Diagnostic { get; internal set; }
    }

    public sealed class StatusHubSessionPatch
    {
        public string Title { get; set; }
        public string Repository { get; set; }
        public string Branch { get; set; }
        public string Status { get; set; }
        public string Summary { get; set; }
        public string Assumption { get; set; }
        public string VerifiedBaseline { get; set; }
        public IList<StatusHubEvidenceInput> Evidence { get; set; }
        public IList<string> NextGates { get; set; }
        public string Machine { get; set; }
        public IList<StatusHubWorktree> Worktrees { get; set; }
        public StatusHubProgressInput Progress { get; set; }
        public StatusHubLowlevelInput Lowlevel { get; set; }
    }

    public sealed class StatusHubQuestionOptionInput
    {
        public string Id { get; set; }
        public string Label { get; set; }
    }

    public sealed class StatusHubQuestionInput
    {
        public string Id { get; set; }
        public string Prompt { get; set; }
        public string Detail { get; set; }
        public IList<StatusHubQuestionOptionInput> Options { get; set; }
        public bool? AllowText { get; set; }
    }

    public sealed class StatusHubQuestion
    {
        public string Id { get; internal set; }
        public string Prompt { get; internal set; }
        public string Detail { get; internal set; }
        public IList<StatusHubQuestionOptionInput> Options { get; internal set; }
        public bool AllowText { get; internal set; }
        public string Status { get; internal set; }
        public string AnsweredAt { get; internal set; }
        public string AnsweredBy { get; internal set; }
        public string AnswerOptionId { get; internal set; }
        public string AnswerText { get; internal set; }
    }

    public sealed class StatusHubReply
    {
        public long Sequence { get; internal set; }
        public string SessionId { get; internal set; }
        public string Type { get; internal set; }
        public string Kind { get; internal set; }
        public string Text { get; internal set; }
        public string AnsweredAt { get; internal set; }
        public string AnsweredBy { get; internal set; }
        public JsonValue Payload { get; internal set; }
    }

    public sealed class StatusHubReplies
    {
        public long After { get; internal set; }
        public long Latest { get; internal set; }
        public IList<StatusHubReply> Items { get; internal set; }
    }

    public sealed class StatusHubSessionSnapshot
    {
        public string Id { get; internal set; }
        public string Title { get; internal set; }
        public string Repository { get; internal set; }
        public string Branch { get; internal set; }
        public string Agent { get; internal set; }
        public string Status { get; internal set; }
        public string Summary { get; internal set; }
        public string Assumption { get; internal set; }
        public string VerifiedBaseline { get; internal set; }
        public IList<StatusHubEvidence> Evidence { get; internal set; }
        public IList<string> NextGates { get; internal set; }
        public string Machine { get; internal set; }
        public IList<StatusHubWorktree> Worktrees { get; internal set; }
        public StatusHubProgress Progress { get; internal set; }
        public StatusHubLowlevel Lowlevel { get; internal set; }
        public string StartedAt { get; internal set; }
        public string UpdatedAt { get; internal set; }
    }

    public sealed class StatusHubCheckpoint
    {
        public StatusHubResult<StatusHubSessionSnapshot> Update { get; internal set; }
        public StatusHubResult<StatusHubReplies> Replies { get; internal set; }
    }

    public sealed class StatusHubClientStatus
    {
        public string SessionId { get; internal set; }
        public bool Degraded { get; internal set; }
        public string DegradedSince { get; internal set; }
        public string LastError { get; internal set; }
        public string LastSuccessAt { get; internal set; }
        public bool Terminal { get; internal set; }
        public long ReplyCursor { get; internal set; }
        public IReadOnlyList<StatusHubWarning> Warnings { get; internal set; }
    }

    public static class StatusHubBuilders
    {
        public static StatusHubSessionPatch ClampSession(StatusHubSessionPatch input, IList<StatusHubWarning> warnings)
        {
            StatusHubSessionPatch source = input ?? new StatusHubSessionPatch();
            StatusHubSessionPatch result = new StatusHubSessionPatch
            {
                Title = CleanOptional(source.Title, StatusHubProtocol.TitleMax),
                Repository = CleanOptional(source.Repository, StatusHubProtocol.RepositoryMax),
                Branch = CleanOptional(source.Branch, StatusHubProtocol.BranchMax),
                Summary = CleanOptional(source.Summary, StatusHubProtocol.SummaryMax),
                Assumption = CleanOptional(source.Assumption, StatusHubProtocol.AssumptionMax),
                VerifiedBaseline = CleanOptional(source.VerifiedBaseline, StatusHubProtocol.VerifiedBaselineMax),
                Machine = CleanOptional(source.Machine, StatusHubProtocol.MachineMax)
            };
            if (source.Status != null)
            {
                if (StatusHubEnums.SessionStatuses.Contains(source.Status)) result.Status = source.Status;
                else AddWarning(warnings, "status", "must be one of running|waiting|blocked|landed|failed");
            }
            if (source.Evidence != null)
            {
                if (source.Evidence.Count > StatusHubProtocol.MaxEvidenceItems) AddWarning(warnings, "evidence", "only the first 8 items are kept");
                List<StatusHubEvidenceInput> items = new List<StatusHubEvidenceInput>();
                for (int index = 0; index < Math.Min(source.Evidence.Count, StatusHubProtocol.MaxEvidenceItems); index++)
                {
                    StatusHubEvidenceInput item = source.Evidence[index];
                    string label = Clean(item == null ? null : item.Label, StatusHubProtocol.EvidenceLabelMax);
                    string url = CleanEvidenceUrl(item == null ? null : item.Url);
                    if (string.IsNullOrEmpty(label) || string.IsNullOrEmpty(url))
                    {
                        AddWarning(warnings, "evidence[" + index.ToString(CultureInfo.InvariantCulture) + "]", "needs a label and an http(s) URL without embedded credentials");
                        continue;
                    }
                    items.Add(new StatusHubEvidenceInput
                    {
                        Id = CleanId(item.Id, 60) ?? "evidence-" + (index + 1).ToString(CultureInfo.InvariantCulture),
                        Label = label,
                        Url = url,
                        State = StatusHubEnums.EvidenceStates.Contains(item.State) ? item.State : "pending"
                    });
                }
                result.Evidence = items;
            }
            if (source.NextGates != null)
            {
                if (source.NextGates.Count > StatusHubProtocol.MaxNextGates) AddWarning(warnings, "nextGates", "only the first 8 entries are kept");
                List<string> gates = new List<string>();
                for (int index = 0; index < Math.Min(source.NextGates.Count, StatusHubProtocol.MaxNextGates); index++)
                {
                    string gate = Clean(source.NextGates[index], StatusHubProtocol.NextGateMax);
                    if (!string.IsNullOrEmpty(gate) && !gates.Contains(gate)) gates.Add(gate);
                }
                result.NextGates = gates;
            }
            if (source.Worktrees != null)
            {
                if (source.Worktrees.Count > StatusHubProtocol.MaxWorktrees) AddWarning(warnings, "worktrees", "only the first 128 entries are kept");
                List<StatusHubWorktree> worktrees = new List<StatusHubWorktree>();
                for (int index = 0; index < Math.Min(source.Worktrees.Count, StatusHubProtocol.MaxWorktrees); index++)
                {
                    StatusHubWorktree item = source.Worktrees[index];
                    string path = Clean(item == null ? null : item.Path, StatusHubProtocol.WorktreePathMax);
                    string commit = Clean(item == null ? null : item.Commit, StatusHubProtocol.WorktreeCommitMax);
                    if (item != null && item.Incomplete)
                    {
                        string reason = Clean(item.IncompleteReason, StatusHubProtocol.StepMax);
                        AddWarning(warnings, "worktrees[" + index.ToString(CultureInfo.InvariantCulture) + "]", "incomplete worktree dropped: " + (string.IsNullOrEmpty(reason) ? "the report was incomplete" : reason));
                        continue;
                    }
                    if (item == null)
                    {
                        AddWarning(warnings, "worktrees[" + index.ToString(CultureInfo.InvariantCulture) + "]", "the inventory row was empty and was not published");
                        continue;
                    }
                    if (string.IsNullOrEmpty(path) || !IsCommit(commit) || item.Bytes < 0)
                    {
                        AddWarning(warnings, "worktrees[" + index.ToString(CultureInfo.InvariantCulture) + "]", "needs a path, a 7-64 hex commit, and a non-negative integer byte size");
                        continue;
                    }
                    worktrees.Add(new StatusHubWorktree
                    {
                        Path = path,
                        Branch = Clean(item.Branch, StatusHubProtocol.WorktreeBranchMax),
                        Commit = commit.ToLowerInvariant(),
                        Bytes = item.Bytes,
                        Dirty = item.Dirty,
                        Incomplete = false
                    });
                }
                result.Worktrees = worktrees;
            }
            if (source.Progress != null)
            {
                result.Progress = ClampProgress(source.Progress);
                if (result.Progress == null) AddWarning(warnings, "progress", "needs completedSteps<=totalSteps<=10000 or percent 0-100");
            }
            if (source.Lowlevel != null)
            {
                result.Lowlevel = ClampLowlevel(source.Lowlevel);
                if (result.Lowlevel == null) AddWarning(warnings, "lowlevel", "needs an allowed state and an endpointLabel without ://, @, or control characters");
            }
            return result;
        }

        public static StatusHubQuestionInput ClampQuestion(StatusHubQuestionInput input, IList<StatusHubWarning> warnings)
        {
            if (input == null) return null;
            string id = CleanId(input.Id, StatusHubProtocol.QuestionIdMax);
            string prompt = Clean(input.Prompt, StatusHubProtocol.QuestionPromptMax);
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(prompt)) return null;
            IList<StatusHubQuestionOptionInput> raw = input.Options ?? new List<StatusHubQuestionOptionInput>();
            if (raw.Count > StatusHubProtocol.QuestionOptionsMax) AddWarning(warnings, "options", "only the first 8 options are kept");
            List<StatusHubQuestionOptionInput> options = new List<StatusHubQuestionOptionInput>();
            for (int index = 0; index < Math.Min(raw.Count, StatusHubProtocol.QuestionOptionsMax); index++)
            {
                StatusHubQuestionOptionInput item = raw[index];
                string rawOptionId = item == null ? null : item.Id;
                string optionId = string.IsNullOrEmpty(rawOptionId)
                    ? "option-" + (index + 1).ToString(CultureInfo.InvariantCulture)
                    : CleanId(rawOptionId, StatusHubProtocol.OptionIdMax);
                string label = Clean(item == null ? null : item.Label, StatusHubProtocol.OptionLabelMax);
                if (!string.IsNullOrEmpty(optionId) && !string.IsNullOrEmpty(label)) options.Add(new StatusHubQuestionOptionInput { Id = optionId, Label = label });
            }
            bool allowText = !input.AllowText.HasValue || input.AllowText.Value;
            if (options.Count == 0 && !allowText) return null;
            return new StatusHubQuestionInput
            {
                Id = id,
                Prompt = prompt,
                Detail = Clean(input.Detail, StatusHubProtocol.QuestionDetailMax),
                Options = options,
                AllowText = allowText
            };
        }

        private static string CleanOptional(string value, int max) { return value == null ? null : Clean(value, max); }

        internal static string Clean(string value, int max)
        {
            if (string.IsNullOrEmpty(value)) return value == null ? string.Empty : string.Empty;
            StringBuilder output = new StringBuilder(Math.Min(value.Length, max));
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if ((current >= '\u0000' && current <= '\u0008') || current == '\u000b' || current == '\u000c' || (current >= '\u000e' && current <= '\u001f')) continue;
                output.Append(current);
            }
            string cleaned = output.ToString().Trim();
            return cleaned.Length > max ? cleaned.Substring(0, max) : cleaned;
        }

        internal static string CleanId(string value, int max)
        {
            string cleaned = Clean(value, max);
            if (string.IsNullOrEmpty(cleaned)) return null;
            for (int index = 0; index < cleaned.Length; index++)
            {
                char current = cleaned[index];
                if (!((current >= 'A' && current <= 'Z') || (current >= 'a' && current <= 'z') || (current >= '0' && current <= '9') || current == '.' || current == '_' || current == ':' || current == '-')) return null;
            }
            return cleaned;
        }

        private static string CleanEvidenceUrl(string value)
        {
            string raw = Clean(value, StatusHubProtocol.EvidenceUrlMax);
            Uri uri;
            if (string.IsNullOrEmpty(raw) || !Uri.TryCreate(raw, UriKind.Absolute, out uri)) return string.Empty;
            if ((uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || !string.IsNullOrEmpty(uri.UserInfo)) return string.Empty;
            return uri.AbsoluteUri;
        }

        private static StatusHubProgressInput ClampProgress(StatusHubProgressInput value)
        {
            bool hasCounts = value.CompletedSteps.HasValue || value.TotalSteps.HasValue;
            if (hasCounts)
            {
                if (!value.CompletedSteps.HasValue || !value.TotalSteps.HasValue || value.CompletedSteps.Value < 0 || value.TotalSteps.Value < 0 || value.TotalSteps.Value > StatusHubProtocol.MaxProgressSteps || value.CompletedSteps.Value > value.TotalSteps.Value) return null;
                return new StatusHubProgressInput
                {
                    CompletedSteps = value.CompletedSteps,
                    TotalSteps = value.TotalSteps,
                    CurrentStep = Clean(value.CurrentStep, StatusHubProtocol.StepMax),
                    NextStep = Clean(value.NextStep, StatusHubProtocol.StepMax),
                    State = StatusHubEnums.ProgressStates.Contains(value.State) ? value.State : null
                };
            }
            if (!value.Percent.HasValue || double.IsNaN(value.Percent.Value) || double.IsInfinity(value.Percent.Value) || value.Percent.Value < 0 || value.Percent.Value > 100) return null;
            return new StatusHubProgressInput
            {
                Percent = Math.Floor(value.Percent.Value + 0.5),
                CurrentStep = Clean(value.CurrentStep, StatusHubProtocol.StepMax),
                NextStep = Clean(value.NextStep, StatusHubProtocol.StepMax),
                State = StatusHubEnums.ProgressStates.Contains(value.State) ? value.State : null
            };
        }

        private static StatusHubLowlevelInput ClampLowlevel(StatusHubLowlevelInput value)
        {
            if (!StatusHubEnums.LowlevelStates.Contains(value.State)) return null;
            string endpoint = Clean(value.EndpointLabel, StatusHubProtocol.LowlevelEndpointLabelMax);
            if (!string.IsNullOrEmpty(endpoint) && (endpoint.IndexOf("://", StringComparison.Ordinal) >= 0 || endpoint.IndexOf('@') >= 0 || HasControl(endpoint))) return null;
            return new StatusHubLowlevelInput
            {
                State = value.State,
                CheapHeadless = value.CheapHeadless,
                Transport = Clean(value.Transport, StatusHubProtocol.LowlevelTransportMax),
                EndpointLabel = endpoint,
                Version = Clean(value.Version, StatusHubProtocol.LowlevelVersionMax),
                LastHeartbeat = Clean(value.LastHeartbeat, StatusHubProtocol.LowlevelHeartbeatMax),
                HeadlessDesktopCount = BoundedCount(value.HeadlessDesktopCount),
                HeadlessWindowCount = BoundedCount(value.HeadlessWindowCount),
                Diagnostic = Clean(value.Diagnostic, StatusHubProtocol.LowlevelDiagnosticMax)
            };
        }

        private static int? BoundedCount(int? value) { return !value.HasValue || (value.Value >= 0 && value.Value <= StatusHubProtocol.LowlevelCountMax) ? value : (int?)null; }
        private static bool IsCommit(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length < 7 || value.Length > StatusHubProtocol.WorktreeCommitMax) return false;
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (!((current >= '0' && current <= '9') || (current >= 'a' && current <= 'f') || (current >= 'A' && current <= 'F'))) return false;
            }
            return true;
        }

        private static bool HasControl(string value)
        {
            for (int index = 0; index < value.Length; index++) if (value[index] < ' ' || value[index] == '\u007f') return true;
            return false;
        }

        private static void AddWarning(IList<StatusHubWarning> warnings, string field, string reason)
        {
            if (warnings != null && warnings.Count < 512) warnings.Add(new StatusHubWarning(field, reason));
        }
    }

    internal sealed class StatusHubSessionState
    {
        public string Title;
        public string Repository;
        public string Branch;
        public string Status = "running";
        public string Summary;
        public string Assumption;
        public string VerifiedBaseline;
        public List<StatusHubEvidenceInput> Evidence;
        public List<string> NextGates;
        public string Machine;
        public List<StatusHubWorktree> Worktrees;
        public StatusHubProgressInput Progress;
        public StatusHubLowlevelInput Lowlevel;

        public void Apply(StatusHubSessionPatch patch)
        {
            if (patch == null) return;
            if (patch.Title != null) Title = patch.Title;
            if (patch.Repository != null) Repository = patch.Repository;
            if (patch.Branch != null) Branch = patch.Branch;
            if (patch.Status != null) Status = patch.Status;
            if (patch.Summary != null) Summary = patch.Summary;
            if (patch.Assumption != null) Assumption = patch.Assumption;
            if (patch.VerifiedBaseline != null) VerifiedBaseline = patch.VerifiedBaseline;
            if (patch.Evidence != null) Evidence = new List<StatusHubEvidenceInput>(patch.Evidence);
            if (patch.NextGates != null) NextGates = new List<string>(patch.NextGates);
            if (patch.Machine != null) Machine = patch.Machine;
            if (patch.Worktrees != null) Worktrees = new List<StatusHubWorktree>(patch.Worktrees);
            if (patch.Progress != null) Progress = patch.Progress;
            if (patch.Lowlevel != null) Lowlevel = patch.Lowlevel;
        }

        public JsonValue ToJson()
        {
            JsonValue root = JsonValue.Object();
            if (Title != null) root.Set("title", Title);
            if (Repository != null) root.Set("repository", Repository);
            if (Branch != null) root.Set("branch", Branch);
            if (Status != null) root.Set("status", Status);
            if (Summary != null) root.Set("summary", Summary);
            if (Assumption != null) root.Set("assumption", Assumption);
            if (VerifiedBaseline != null) root.Set("verifiedBaseline", VerifiedBaseline);
            if (Evidence != null) root.Set("evidence", StatusHubWire.EvidenceArray(Evidence));
            if (NextGates != null) root.Set("nextGates", StatusHubWire.StringArray(NextGates));
            if (Machine != null) root.Set("machine", Machine);
            if (Worktrees != null) root.Set("worktrees", StatusHubWire.WorktreeArray(Worktrees));
            if (Progress != null) root.Set("progress", StatusHubWire.ProgressObject(Progress));
            if (Lowlevel != null) root.Set("lowlevel", StatusHubWire.LowlevelObject(Lowlevel));
            return root;
        }
    }

    internal static class StatusHubWire
    {
        public static JsonValue StringArray(IEnumerable<string> values)
        {
            JsonValue array = JsonValue.Array();
            if (values != null) foreach (string value in values) array.Add(JsonValue.String(value));
            return array;
        }

        public static JsonValue EvidenceArray(IEnumerable<StatusHubEvidenceInput> values)
        {
            JsonValue array = JsonValue.Array();
            if (values != null)
            {
                foreach (StatusHubEvidenceInput item in values)
                {
                    array.Add(JsonValue.Object().Set("id", item.Id).Set("label", item.Label).Set("url", item.Url).Set("state", item.State));
                }
            }
            return array;
        }

        public static JsonValue WorktreeArray(IEnumerable<StatusHubWorktree> values)
        {
            JsonValue array = JsonValue.Array();
            if (values != null)
            {
                foreach (StatusHubWorktree item in values)
                {
                    if (item == null || item.Incomplete) continue;
                    array.Add(JsonValue.Object().Set("path", item.Path).Set("branch", item.Branch).Set("commit", item.Commit).Set("bytes", item.Bytes).Set("dirty", item.Dirty));
                }
            }
            return array;
        }

        public static JsonValue ProgressObject(StatusHubProgressInput value)
        {
            JsonValue result = JsonValue.Object();
            if (value.CompletedSteps.HasValue) result.Set("completedSteps", value.CompletedSteps.Value);
            if (value.TotalSteps.HasValue) result.Set("totalSteps", value.TotalSteps.Value);
            if (value.Percent.HasValue) result.Set("percent", value.Percent.Value);
            if (value.CurrentStep != null) result.Set("currentStep", value.CurrentStep);
            if (value.NextStep != null) result.Set("nextStep", value.NextStep);
            if (value.State != null) result.Set("state", value.State);
            return result;
        }

        public static JsonValue LowlevelObject(StatusHubLowlevelInput value)
        {
            JsonValue result = JsonValue.Object();
            result.Set("state", value.State);
            result.Set("cheapHeadless", value.CheapHeadless.HasValue ? JsonValue.Bool(value.CheapHeadless.Value) : JsonValue.Null());
            result.Set("transport", value.Transport ?? string.Empty);
            result.Set("endpointLabel", value.EndpointLabel ?? string.Empty);
            result.Set("version", value.Version ?? string.Empty);
            result.Set("lastHeartbeat", value.LastHeartbeat ?? string.Empty);
            result.Set("headlessDesktopCount", value.HeadlessDesktopCount.HasValue ? JsonValue.Number(value.HeadlessDesktopCount.Value) : JsonValue.Null());
            result.Set("headlessWindowCount", value.HeadlessWindowCount.HasValue ? JsonValue.Number(value.HeadlessWindowCount.Value) : JsonValue.Null());
            result.Set("diagnostic", value.Diagnostic ?? string.Empty);
            return result;
        }

        public static JsonValue QuestionObject(StatusHubQuestionInput value)
        {
            JsonValue options = JsonValue.Array();
            if (value.Options != null)
                foreach (StatusHubQuestionOptionInput option in value.Options) options.Add(JsonValue.Object().Set("id", option.Id).Set("label", option.Label));
            return JsonValue.Object().Set("id", value.Id).Set("prompt", value.Prompt).Set("detail", value.Detail ?? string.Empty).Set("options", options).Set("allowText", value.AllowText.HasValue ? value.AllowText.Value : true);
        }

        public static StatusHubSessionSnapshot Snapshot(JsonValue value)
        {
            if (value == null || value.Kind != JsonKind.Object) return null;
            StatusHubSessionSnapshot result = new StatusHubSessionSnapshot
            {
                Id = GetString(value, "id"),
                Title = GetString(value, "title"),
                Repository = GetString(value, "repository"),
                Branch = GetString(value, "branch"),
                Agent = GetString(value, "agent"),
                Status = GetString(value, "status"),
                Summary = GetString(value, "summary"),
                Assumption = GetString(value, "assumption"),
                VerifiedBaseline = GetString(value, "verifiedBaseline"),
                Machine = GetString(value, "machine"),
                StartedAt = GetString(value, "startedAt"),
                UpdatedAt = GetString(value, "updatedAt"),
                Evidence = new List<StatusHubEvidence>(),
                NextGates = new List<string>(),
                Worktrees = new List<StatusHubWorktree>()
            };
            JsonValue evidence = value.Get("evidence");
            if (evidence != null && evidence.Kind == JsonKind.Array)
                foreach (JsonValue item in evidence.Items) if (item != null && item.Kind == JsonKind.Object) result.Evidence.Add(new StatusHubEvidence { Id = GetString(item, "id"), Label = GetString(item, "label"), Url = GetString(item, "url"), State = GetString(item, "state") });
            JsonValue gates = value.Get("nextGates");
            if (gates != null && gates.Kind == JsonKind.Array)
                foreach (JsonValue item in gates.Items) if (item.Kind == JsonKind.String) result.NextGates.Add(item.StringValue);
            JsonValue worktrees = value.Get("worktrees");
            if (worktrees != null && worktrees.Kind == JsonKind.Array)
                foreach (JsonValue item in worktrees.Items) if (item != null && item.Kind == JsonKind.Object) result.Worktrees.Add(new StatusHubWorktree { Path = GetString(item, "path"), Branch = GetString(item, "branch"), Commit = GetString(item, "commit"), Bytes = GetLong(item.Get("bytes")), Dirty = GetBool(item, "dirty") });
            result.Progress = ParseProgress(value.Get("progress"));
            result.Lowlevel = ParseLowlevel(value.Get("lowlevel"));
            return result;
        }

        public static StatusHubQuestion Question(JsonValue value)
        {
            if (value == null || value.Kind != JsonKind.Object) return null;
            StatusHubQuestion result = new StatusHubQuestion { Id = GetString(value, "id"), Prompt = GetString(value, "prompt"), Detail = GetString(value, "detail"), AllowText = GetBool(value, "allowText"), Status = GetString(value, "status"), Options = new List<StatusHubQuestionOptionInput>() };
            JsonValue options = value.Get("options");
            if (options != null && options.Kind == JsonKind.Array)
                foreach (JsonValue item in options.Items) if (item != null && item.Kind == JsonKind.Object) result.Options.Add(new StatusHubQuestionOptionInput { Id = GetString(item, "id"), Label = GetString(item, "label") });
            JsonValue answer = value.Get("answer");
            if (answer != null && answer.Kind == JsonKind.Object)
            {
                result.AnswerOptionId = GetString(answer, "optionId");
                result.AnswerText = GetString(answer, "text");
                result.AnsweredAt = GetString(answer, "answeredAt");
                result.AnsweredBy = GetString(answer, "answeredBy");
            }
            return result;
        }

        public static StatusHubReply Reply(JsonValue value)
        {
            if (value == null || value.Kind != JsonKind.Object) return null;
            JsonValue payload = value.Get("payload");
            return new StatusHubReply
            {
                Sequence = GetLong(value.Get("seq")),
                SessionId = GetString(value, "sessionId"),
                Type = GetString(value, "type"),
                Kind = GetString(payload, "kind"),
                Text = GetString(payload, "text"),
                AnsweredAt = GetString(payload, "answeredAt"),
                AnsweredBy = GetString(payload, "answeredBy"),
                Payload = payload == null ? JsonValue.Null() : payload.Clone()
            };
        }

        public static string GetString(JsonValue value, string name)
        {
            if (value == null || value.Kind != JsonKind.Object) return string.Empty;
            JsonValue child = value.Get(name);
            return child == null ? string.Empty : child.AsString(string.Empty);
        }

        public static bool GetBool(JsonValue value, string name)
        {
            if (value == null || value.Kind != JsonKind.Object) return false;
            JsonValue child = value.Get(name);
            return child != null && child.AsBool(false);
        }

        public static long GetLong(JsonValue value)
        {
            if (value == null || value.Kind != JsonKind.Number || !value.IsSafeInteger) return 0;
            return (long)value.NumberValue;
        }

        private static StatusHubProgress ParseProgress(JsonValue value)
        {
            if (value == null || value.Kind != JsonKind.Object) return null;
            JsonValue completed = value.Get("completedSteps");
            JsonValue total = value.Get("totalSteps");
            return new StatusHubProgress
            {
                CompletedSteps = completed != null && completed.IsSafeInteger ? (int?)GetLong(completed) : null,
                TotalSteps = total != null && total.IsSafeInteger ? (int?)GetLong(total) : null,
                Percent = (int)GetLong(value.Get("percent")),
                CurrentStep = GetString(value, "currentStep"),
                NextStep = GetString(value, "nextStep"),
                State = GetString(value, "state")
            };
        }

        private static StatusHubLowlevel ParseLowlevel(JsonValue value)
        {
            if (value == null || value.Kind != JsonKind.Object) return null;
            JsonValue cheap = value.Get("cheapHeadless");
            JsonValue desktop = value.Get("headlessDesktopCount");
            JsonValue window = value.Get("headlessWindowCount");
            return new StatusHubLowlevel
            {
                State = GetString(value, "state"),
                CheapHeadless = cheap == null || cheap.Kind != JsonKind.Bool ? (bool?)null : cheap.BoolValue,
                Transport = GetString(value, "transport"),
                EndpointLabel = GetString(value, "endpointLabel"),
                Version = GetString(value, "version"),
                LastHeartbeat = GetString(value, "lastHeartbeat"),
                HeadlessDesktopCount = desktop != null && desktop.IsSafeInteger ? (int?)GetLong(desktop) : null,
                HeadlessWindowCount = window != null && window.IsSafeInteger ? (int?)GetLong(window) : null,
                Diagnostic = GetString(value, "diagnostic")
            };
        }
    }

    public sealed class StatusHubClient : IDisposable
    {
        private readonly object _stateLock = new object();
        private readonly object _rateLock = new object();
        private readonly StatusHubClientOptions _options;
        private readonly IStatusHubTransport _transport;
        private readonly bool _ownsTransport;
        private readonly string _baseUrl;
        private readonly string _sessionId;
        private readonly string _sessionKey;
        private readonly List<DateTimeOffset> _requestStamps = new List<DateTimeOffset>();
        private readonly SemaphoreSlim _sendGate = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _replyGate = new SemaphoreSlim(1, 1);
        private readonly Timer _heartbeatTimer;
        private StatusHubSessionState _state;
        private string _lastSentJson = string.Empty;
        private DateTimeOffset _lastSentAt;
        private long _replyCursor;
        private bool _created;
        private bool _terminal;
        private bool _closed;
        private bool _closing;
        private bool _finishStarted;
        private bool _cleanupDone;
        private bool _processExitRegistered;
        private Task<StatusHubResult<StatusHubSessionSnapshot>> _finishTask;
        private DateTimeOffset _degradedUntil;
        private readonly List<StatusHubWarning> _warnings = new List<StatusHubWarning>();

        private sealed class SessionWireSnapshot
        {
            public JsonValue Payload;
            public string StateJson;
            public bool IncludeAgentIdentity;
        }

        public string SessionId { get { return _sessionId; } }
        public string LastError { get; private set; }
        public string LastSuccessAt { get; private set; }
        public string DegradedSince { get; private set; }
        public IList<StatusHubWarning> Warnings { get { lock (_stateLock) return new List<StatusHubWarning>(_warnings); } }
        public bool Degraded { get { return _degradedUntil == DateTimeOffset.MaxValue || (_degradedUntil != default(DateTimeOffset) && Now() < _degradedUntil); } }
        public bool Terminal { get { lock (_stateLock) return _terminal; } }

        public StatusHubClient(StatusHubClientOptions options)
        {
            _options = options ?? new StatusHubClientOptions();
            _baseUrl = NormalizeBaseUrl(_options.BaseUrl, _options.HasExplicitBaseUrl);
            _sessionId = StatusHubBuilders.CleanId(_options.SessionId, 120) ?? string.Empty;
            string requestedSessionKey = _options.SessionKey;
            _sessionKey = string.IsNullOrEmpty(requestedSessionKey) ? GenerateSessionKey() : (IsExactSessionKey(requestedSessionKey) ? requestedSessionKey : string.Empty);
            try
            {
                _transport = _options.Transport ?? new HttpClientStatusHubTransport();
                _ownsTransport = _options.Transport == null;
            }
            catch
            {
                _transport = new NullTransport();
                _ownsTransport = false;
            }
            _state = new StatusHubSessionState();
            if (string.IsNullOrEmpty(_sessionId)) RecordDegraded("INVALID_SESSION_ID", "The session id must use only letters, digits, dot, underscore, colon, or hyphen.", false);
            if (!IsExactSessionKey(_sessionKey)) RecordDegraded("INVALID_SESSION_KEY", "The session key must be exactly 64 lowercase hexadecimal characters.", false);
            if (string.IsNullOrEmpty(IngestToken())) RecordDegraded("MISSING_INGEST_TOKEN", "AGENT_INGEST_TOKEN is not configured, so hub writes are recorded no-ops.", false);
            if (_options.RegisterProcessExit)
            {
                try { AppDomain.CurrentDomain.ProcessExit += OnProcessExit; _processExitRegistered = true; } catch { }
            }
            if (_options.HeartbeatInterval > TimeSpan.Zero)
            {
                TimeSpan heartbeat = _options.HeartbeatInterval < TimeSpan.FromMinutes(2) ? TimeSpan.FromMinutes(2) : _options.HeartbeatInterval;
                try
                {
                    double intervalMs = heartbeat.TotalMilliseconds / 4;
                    if (double.IsNaN(intervalMs) || double.IsInfinity(intervalMs) || intervalMs > TimeSpan.MaxValue.TotalMilliseconds) intervalMs = TimeSpan.FromMinutes(2).TotalMilliseconds;
                    intervalMs = Math.Max(250, intervalMs);
                    TimeSpan timerInterval = TimeSpan.FromMilliseconds(intervalMs);
                    _heartbeatTimer = new Timer(HeartbeatTick, null, timerInterval, timerInterval);
                }
                catch { _heartbeatTimer = null; }
            }
        }

        public static string GenerateSessionKey(int bytes = 32)
        {
            int count = Math.Max(12, bytes);
            byte[] random = new byte[count];
            try
            {
                using (System.Security.Cryptography.RandomNumberGenerator generator = System.Security.Cryptography.RandomNumberGenerator.Create()) generator.GetBytes(random);
            }
            catch
            {
                return string.Empty;
            }
            StringBuilder result = new StringBuilder(count * 2);
            for (int index = 0; index < random.Length; index++) result.Append(random[index].ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }

        public static async Task<StatusHubClient> CreateAsync(StatusHubClientOptions options = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            StatusHubClientOptions chosen = options ?? new StatusHubClientOptions();
            IStatusHubTransport transport = chosen.Transport;
            bool ownsTransport = false;
            try
            {
                if (transport == null) { transport = new HttpClientStatusHubTransport(); ownsTransport = true; }
                string candidate;
                bool validBaseUrl = TryNormalizeBaseUrl(chosen.BaseUrl, chosen.HasExplicitBaseUrl, out candidate);
                StatusHubResult<string> probe = validBaseUrl
                    ? await ResolveBaseUrlAsync(candidate, transport, chosen.Timeout, chosen.DelayAsync, cancellationToken).ConfigureAwait(false)
                    : StatusHubResult<string>.Failure("INVALID_BASE_URL", "The Status Hub base URL must be an absolute http(s) URL without credentials or control characters.");
                StatusHubClient client = new StatusHubClient(chosen.CloneWithBaseUrl(candidate));
                if (ownsTransport && chosen.Transport == null)
                {
                    // The constructor creates its own default transport when
                    // Transport is null; release the probe transport instead.
                    if (transport is IDisposable disposable) disposable.Dispose();
                }
                if (!probe.Ok)
                {
                    client.RecordDegraded(probe.Code, probe.Error, true);
                    return client;
                }
                await client.UpdateAsync(null, cancellationToken).ConfigureAwait(false);
                return client;
            }
            catch
            {
                if (ownsTransport && transport is IDisposable disposable) disposable.Dispose();
                StatusHubClient client = new StatusHubClient(chosen);
                client.RecordDegraded("CREATE_FAILED", "The Status Hub client could not be initialized.", true);
                return client;
            }
        }

        public static async Task<StatusHubResult<string>> ResolveBaseUrlAsync(string baseUrl = null, IStatusHubTransport transport = null, TimeSpan? timeout = null, Func<TimeSpan, CancellationToken, Task> delayAsync = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            string candidate;
            if (!TryNormalizeBaseUrl(baseUrl, baseUrl != null, out candidate)) return StatusHubResult<string>.Failure("INVALID_BASE_URL", "The Status Hub base URL must be an absolute http(s) URL without credentials or control characters.");
            IStatusHubTransport chosen = transport;
            bool owns = false;
            try
            {
                if (chosen == null) { chosen = new HttpClientStatusHubTransport(); owns = true; }
                using (CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    deadline.CancelAfter(timeout.GetValueOrDefault(TimeSpan.FromSeconds(10)));
                    StatusHubTransportRequest request = new StatusHubTransportRequest
                    {
                        Method = "GET",
                        Uri = new Uri(candidate + StatusHubProtocol.HealthPath, UriKind.Absolute),
                        Timeout = timeout.GetValueOrDefault(TimeSpan.FromSeconds(10)),
                        MaxResponseBytes = StatusHubProtocol.MaxResponseBytes
                    };
                    request.Headers["accept"] = "application/json";
                    StatusHubTransportResponse response = await chosen.SendAsync(request, deadline.Token).ConfigureAwait(false);
                    if (response == null) return StatusHubResult<string>.Failure("HEALTH_FAILED", "The hub health route returned no response.", 0);
                    if (response.StatusCode < 200 || response.StatusCode >= 300) return StatusHubResult<string>.Failure("HEALTH_FAILED", "The hub health route did not answer successfully.", response.StatusCode);
                    return StatusHubResult<string>.Success(candidate);
                }
            }
            catch (OperationCanceledException)
            {
                return StatusHubResult<string>.Failure("UNREACHABLE", "The hub health route exceeded its bounded deadline.");
            }
            catch
            {
                return StatusHubResult<string>.Failure("UNREACHABLE", "The hub health route could not be reached.");
            }
            finally
            {
                if (owns && chosen is IDisposable disposable) disposable.Dispose();
            }
        }

        public StatusHubClientStatus GetStatus()
        {
            lock (_stateLock)
            {
                return new StatusHubClientStatus
                {
                    SessionId = _sessionId,
                    Degraded = Degraded,
                    DegradedSince = DegradedSince ?? string.Empty,
                    LastError = LastError ?? string.Empty,
                    LastSuccessAt = LastSuccessAt ?? string.Empty,
                    Terminal = _terminal,
                    ReplyCursor = _replyCursor,
                    Warnings = new List<StatusHubWarning>(_warnings)
                };
            }
        }

        public async Task<StatusHubResult<StatusHubSessionSnapshot>> UpdateAsync(StatusHubSessionPatch patch = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            try
            {
                await _sendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    string desired;
                    bool created;
                    lock (_stateLock)
                    {
                        if (_terminal || _finishStarted || _closing) return StatusHubResult<StatusHubSessionSnapshot>.Failure("TERMINAL", "The session already sent or began its terminal status.", warnings: _warnings);
                        StatusHubSessionPatch clamped = StatusHubBuilders.ClampSession(patch, _warnings);
                        _state.Apply(clamped);
                        desired = StatusHubJson.Serialize(_state.ToJson());
                        created = _created;
                    }
                    DateTimeOffset now = Now();
                    if (created && desired == _lastSentJson && now - _lastSentAt < CoalesceWindow())
                    {
                        return StatusHubResult<StatusHubSessionSnapshot>.Success(CurrentSnapshot(), _warnings, coalesced: true);
                    }
                    if (IsTemporaryDegraded()) return StatusHubResult<StatusHubSessionSnapshot>.Failure("DEGRADED", "The hub is in a temporary degraded interval; this write was suppressed.", degraded: true, warnings: _warnings);
                    SessionWireSnapshot snapshotToSend = BuildSessionWireSnapshot();
                    desired = snapshotToSend.StateJson;
                    StatusHubResult<JsonValue> wire = await SendPayloadAsync(StatusHubProtocol.SessionsPath, "POST", snapshotToSend.Payload, snapshotToSend.IncludeAgentIdentity, true, cancellationToken).ConfigureAwait(false);
                    if (!wire.Ok) return StatusHubResult<StatusHubSessionSnapshot>.Failure(wire.Code, wire.Error, wire.StatusCode, wire.Degraded, _warnings, wire.RetryAfter, wire.OldestSequence);
                    JsonValue session = wire.Data == null ? null : wire.Data.Get("session");
                    StatusHubSessionSnapshot snapshot = StatusHubWire.Snapshot(session);
                    if (snapshot == null) return StatusHubResult<StatusHubSessionSnapshot>.Failure("BAD_RESPONSE", "The hub response did not contain a session.", wire.StatusCode, warnings: _warnings);
                    lock (_stateLock)
                    {
                        _created = true;
                        _lastSentJson = desired;
                        _lastSentAt = Now();
                    }
                    return StatusHubResult<StatusHubSessionSnapshot>.Success(snapshot, _warnings);
                }
                finally
                {
                    _sendGate.Release();
                }
            }
            catch (OperationCanceledException) { return StatusHubResult<StatusHubSessionSnapshot>.Failure("CANCELLED", "The session update was cancelled.", warnings: _warnings); }
            catch { return StatusHubResult<StatusHubSessionSnapshot>.Failure("UPDATE_FAILED", "The session update could not be completed.", warnings: _warnings); }
        }

        public async Task<StatusHubResult<StatusHubQuestion>> PublishQuestionAsync(StatusHubQuestionInput question, CancellationToken cancellationToken = default(CancellationToken))
        {
            try
            {
                if (!_created)
                {
                    StatusHubResult<StatusHubSessionSnapshot> created = await UpdateAsync(null, cancellationToken).ConfigureAwait(false);
                    if (!created.Ok) return StatusHubResult<StatusHubQuestion>.Failure(created.Code, created.Error, created.StatusCode, created.Degraded, _warnings);
                }
                StatusHubQuestionInput clamped = StatusHubBuilders.ClampQuestion(question, _warnings);
                if (clamped == null) return StatusHubResult<StatusHubQuestion>.Failure("INVALID_QUESTION", "A question needs an id, a prompt, and at least one option or a text answer.", warnings: _warnings);
                string path = StatusHubProtocol.SessionsPath + "/" + Uri.EscapeDataString(_sessionId) + "/questions";
                StatusHubResult<JsonValue> wire = await SendPayloadAsync(path, "POST", StatusHubWire.QuestionObject(clamped), false, true, cancellationToken).ConfigureAwait(false);
                if (!wire.Ok) return StatusHubResult<StatusHubQuestion>.Failure(wire.Code, wire.Error, wire.StatusCode, wire.Degraded, _warnings, wire.RetryAfter, wire.OldestSequence);
                StatusHubQuestion answer = StatusHubWire.Question(wire.Data == null ? null : wire.Data.Get("question"));
                return answer == null
                    ? StatusHubResult<StatusHubQuestion>.Failure("BAD_RESPONSE", "The hub response did not contain a question.", wire.StatusCode, warnings: _warnings)
                    : StatusHubResult<StatusHubQuestion>.Success(answer, _warnings);
            }
            catch (OperationCanceledException) { return StatusHubResult<StatusHubQuestion>.Failure("CANCELLED", "The question publish was cancelled.", warnings: _warnings); }
            catch { return StatusHubResult<StatusHubQuestion>.Failure("QUESTION_FAILED", "The question could not be published.", warnings: _warnings); }
        }

        public async Task<StatusHubResult<StatusHubReplies>> PollRepliesAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            try
            {
                await _replyGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return StatusHubResult<StatusHubReplies>.Failure("CANCELLED", "The reply poll was cancelled before it could acquire its cursor lock.", warnings: _warnings);
            }
            catch
            {
                return StatusHubResult<StatusHubReplies>.Failure("REPLIES_FAILED", "The reply cursor lock could not be acquired.", warnings: _warnings);
            }
            try
            {
                if (!_created) return StatusHubResult<StatusHubReplies>.Success(new StatusHubReplies { After = _replyCursor, Latest = _replyCursor, Items = new List<StatusHubReply>() }, _warnings);
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        string path = StatusHubProtocol.SessionsPath + "/" + Uri.EscapeDataString(_sessionId) + "/replies?after=" + _replyCursor.ToString(CultureInfo.InvariantCulture);
                        StatusHubResult<JsonValue> wire = await SendRequestAsync(path, "GET", null, cancellationToken).ConfigureAwait(false);
                        if (!wire.Ok)
                        {
                            if (wire.StatusCode == 409 && wire.OldestSequence.HasValue && wire.OldestSequence.Value > 0)
                            {
                                _replyCursor = wire.OldestSequence.Value - 1;
                                continue;
                            }
                            return StatusHubResult<StatusHubReplies>.Failure(wire.Code, wire.Error, wire.StatusCode, wire.Degraded, _warnings, wire.RetryAfter, wire.OldestSequence);
                        }
                        JsonValue data = wire.Data;
                        List<StatusHubReply> replies = new List<StatusHubReply>();
                        JsonValue rawReplies = data == null ? null : data.Get("replies");
                        if (rawReplies != null && rawReplies.Kind == JsonKind.Array)
                            foreach (JsonValue item in rawReplies.Items) { StatusHubReply reply = StatusHubWire.Reply(item); if (reply != null) replies.Add(reply); }
                        long latest = StatusHubWire.GetLong(data == null ? null : data.Get("latest"));
                        if (latest >= _replyCursor) _replyCursor = latest;
                        Recover();
                        return StatusHubResult<StatusHubReplies>.Success(new StatusHubReplies { After = _replyCursor, Latest = latest, Items = replies }, _warnings);
                    }
                    catch (OperationCanceledException) { return StatusHubResult<StatusHubReplies>.Failure("CANCELLED", "The reply poll was cancelled.", warnings: _warnings); }
                    catch { return StatusHubResult<StatusHubReplies>.Failure("REPLIES_FAILED", "The reply inbox could not be read.", warnings: _warnings); }
                }
                return StatusHubResult<StatusHubReplies>.Failure("CURSOR_RESYNC_FAILED", "The reply cursor could not be resynchronized.", warnings: _warnings);
            }
            finally { _replyGate.Release(); }
        }

        public async Task<StatusHubResult<StatusHubCheckpoint>> PollAtCheckpointAsync(StatusHubSessionPatch patch = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            StatusHubResult<StatusHubSessionSnapshot> update = await UpdateAsync(patch, cancellationToken).ConfigureAwait(false);
            StatusHubResult<StatusHubReplies> replies = await PollRepliesAsync(cancellationToken).ConfigureAwait(false);
            return StatusHubResult<StatusHubCheckpoint>.Success(new StatusHubCheckpoint { Update = update, Replies = replies }, _warnings);
        }

        public Task<StatusHubResult<StatusHubSessionSnapshot>> FinishAsync(string status = "waiting", StatusHubSessionPatch partial = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (_stateLock)
            {
                if (_finishTask != null) return _finishTask;
                if (_terminal) return Task.FromResult(StatusHubResult<StatusHubSessionSnapshot>.Success(CurrentSnapshot(), _warnings, alreadyTerminal: true));
                _finishStarted = true;
                _finishTask = FinishCoreAsync(status, partial, cancellationToken);
                return _finishTask;
            }
        }

        private async Task<StatusHubResult<StatusHubSessionSnapshot>> FinishCoreAsync(string status, StatusHubSessionPatch partial, CancellationToken cancellationToken)
        {
            try
            {
                using (CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    deadline.CancelAfter(FinishDeadline());
                    await _sendGate.WaitAsync(deadline.Token).ConfigureAwait(false);
                    try
                    {
                        lock (_stateLock)
                        {
                            StatusHubSessionPatch patch = StatusHubBuilders.ClampSession(partial, _warnings) ?? new StatusHubSessionPatch();
                            patch.Status = StatusHubEnums.TerminalStatuses.Contains(status) ? status : "waiting";
                            _state.Apply(patch);
                        }
                        SessionWireSnapshot snapshotToSend = BuildSessionWireSnapshot();
                        StatusHubResult<JsonValue> wire = await SendPayloadAsync(StatusHubProtocol.SessionsPath, "POST", snapshotToSend.Payload, snapshotToSend.IncludeAgentIdentity, false, deadline.Token).ConfigureAwait(false);
                        lock (_stateLock) _terminal = true;
                        if (!wire.Ok) return StatusHubResult<StatusHubSessionSnapshot>.Failure(wire.Code, wire.Error, wire.StatusCode, wire.Degraded, _warnings, wire.RetryAfter, wire.OldestSequence);
                        StatusHubSessionSnapshot snapshot = StatusHubWire.Snapshot(wire.Data == null ? null : wire.Data.Get("session"));
                        return snapshot == null
                            ? StatusHubResult<StatusHubSessionSnapshot>.Failure("BAD_RESPONSE", "The terminal response did not contain a session.", wire.StatusCode, warnings: _warnings)
                            : StatusHubResult<StatusHubSessionSnapshot>.Success(snapshot, _warnings);
                    }
                    finally
                    {
                        _sendGate.Release();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                lock (_stateLock) _terminal = true;
                return StatusHubResult<StatusHubSessionSnapshot>.Failure("FINISH_TIMEOUT", "The terminal update missed its bounded deadline.", warnings: _warnings);
            }
            catch
            {
                lock (_stateLock) _terminal = true;
                return StatusHubResult<StatusHubSessionSnapshot>.Failure("FINISH_FAILED", "The terminal update could not be completed.", warnings: _warnings);
            }
            finally
            {
                CloseCore();
            }
        }

        public void Close()
        {
            CloseCore();
        }

        public void Dispose()
        {
            FinishForShutdown();
        }

        private SessionWireSnapshot BuildSessionWireSnapshot()
        {
            lock (_stateLock)
            {
                JsonValue state = _state.ToJson();
                string stateJson = StatusHubJson.Serialize(state);
                JsonValue payload = state.Clone().Set("id", _sessionId);
                return new SessionWireSnapshot { Payload = payload, StateJson = stateJson, IncludeAgentIdentity = !_created };
            }
        }

        private async Task<StatusHubResult<JsonValue>> SendPayloadAsync(string path, string method, JsonValue payload, bool includeIdentity, bool allowRetries, CancellationToken cancellationToken)
        {
            if (_closed && !_closing) return StatusHubResult<JsonValue>.Failure("CLOSED", "The client is closed.");
            if (string.IsNullOrEmpty(_baseUrl)) return RecordDegradedResult<JsonValue>("INVALID_BASE_URL", "The Status Hub base URL must be an absolute http(s) URL without credentials or control characters.");
            if (string.IsNullOrEmpty(IngestToken())) return RecordDegradedResult<JsonValue>("MISSING_INGEST_TOKEN", "AGENT_INGEST_TOKEN is not configured, so hub writes are recorded no-ops.");
            if (!IsExactSessionKey(_sessionKey)) return RecordDegradedResult<JsonValue>("INVALID_SESSION_KEY", "The session key must be exactly 64 lowercase hexadecimal characters.");
            if (IsTemporaryDegraded()) return StatusHubResult<JsonValue>.Failure("DEGRADED", "The hub is in a temporary degraded interval; this write was suppressed.", degraded: true, warnings: _warnings);
            StatusHubPrivateEmissionResult emission = await StatusHubPrivateEmission.BuildAndValidateAsync(payload, includeIdentity, cancellationToken).ConfigureAwait(false);
            if (!emission.Ok) return StatusHubResult<JsonValue>.Failure(emission.Code, emission.Error, warnings: _warnings);
            if (Encoding.UTF8.GetByteCount(emission.Body) > StatusHubProtocol.MaxBodyBytes) return StatusHubResult<JsonValue>.Failure("BODY_TOO_LARGE", "The composed request exceeds the 64 KiB body limit even after clamping.", warnings: _warnings);
            int attempts = allowRetries ? Math.Max(1, _options.MaxSendAttempts) : 1;
            TimeSpan delay = TimeSpan.FromMilliseconds(500);
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                StatusHubResult<JsonValue> result = await SendRequestAsync(path, method, emission.Body, cancellationToken).ConfigureAwait(false);
                if (result.Ok) { Recover(); return result; }
                if (!allowRetries || (result.StatusCode != 0 && result.StatusCode < 500 && result.StatusCode != 429)) { LastError = result.Error; return result; }
                if (attempt + 1 >= attempts) break;
                TimeSpan wait = result.StatusCode == 429 && result.RetryAfter.HasValue ? result.RetryAfter.Value : Jitter(delay);
                if (wait > BackoffCap()) wait = BackoffCap();
                await Delay(wait, cancellationToken).ConfigureAwait(false);
                delay = TimeSpan.FromMilliseconds(Math.Min(BackoffCap().TotalMilliseconds, delay.TotalMilliseconds * 2));
            }
            return RecordDegradedResult<JsonValue>("DEGRADED", "The hub kept failing after the bounded retry budget.", temporary: true);
        }

        private async Task<StatusHubResult<JsonValue>> SendRequestAsync(string path, string method, string body, CancellationToken cancellationToken)
        {
            try
            {
                await WaitForRateAsync(cancellationToken).ConfigureAwait(false);
                using (CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    deadline.CancelAfter(Timeout());
                    StatusHubTransportRequest request = new StatusHubTransportRequest
                    {
                        Method = method,
                        Uri = new Uri(_baseUrl + path, UriKind.Absolute),
                        Body = body,
                        MaxResponseBytes = StatusHubProtocol.MaxResponseBytes,
                        Timeout = Timeout()
                    };
                    request.Headers["accept"] = "application/json";
                    request.Headers[StatusHubProtocol.AgentIngestTokenHeader] = IngestToken();
                    request.Headers[StatusHubProtocol.SessionKeyHeader] = _sessionKey;
                    StatusHubTransportResponse response = await _transport.SendAsync(request, deadline.Token).ConfigureAwait(false);
                    if (response == null) return StatusHubResult<JsonValue>.Failure("TRANSPORT", "The hub returned no response.");
                    if (Encoding.UTF8.GetByteCount(response.Body ?? string.Empty) > StatusHubProtocol.MaxResponseBytes) return StatusHubResult<JsonValue>.Failure("RESPONSE_TOO_LARGE", "The hub response exceeded the bounded size.", response.StatusCode);
                    JsonValue payload = JsonValue.Object();
                    if (!string.IsNullOrEmpty(response.Body))
                    {
                        string parseError;
                        if (!StatusHubJson.TryParse(response.Body, out payload, out parseError)) return StatusHubResult<JsonValue>.Failure("BAD_JSON", "The hub returned a response that is not valid bounded JSON.", response.StatusCode);
                    }
                    if (response.StatusCode < 200 || response.StatusCode >= 300)
                    {
                        string code = "HTTP_" + response.StatusCode.ToString(CultureInfo.InvariantCulture);
                        TimeSpan? retryAfter = ParseRetryAfter(response.Headers);
                        long? oldest = ParseHeaderLong(response.Headers, StatusHubProtocol.OldestSequenceHeader);
                        return StatusHubResult<JsonValue>.Failure(code, "The hub rejected the request.", response.StatusCode, retryAfter: retryAfter, oldestSequence: oldest);
                    }
                    return StatusHubResult<JsonValue>.Success(payload);
                }
            }
            catch (OperationCanceledException) { return StatusHubResult<JsonValue>.Failure("TRANSPORT", "The hub did not answer within the bounded deadline."); }
            catch (InvalidDataException) { return StatusHubResult<JsonValue>.Failure("RESPONSE_TOO_LARGE", "The hub response exceeded the bounded size."); }
            catch { return StatusHubResult<JsonValue>.Failure("TRANSPORT", "The hub could not be reached."); }
        }

        private async Task WaitForRateAsync(CancellationToken cancellationToken)
        {
            int limit = Math.Min(StatusHubProtocol.ClientRequestsPerMinute, Math.Max(1, _options.RequestsPerMinute));
            while (true)
            {
                TimeSpan wait = TimeSpan.Zero;
                DateTimeOffset now = Now();
                lock (_rateLock)
                {
                    _requestStamps.RemoveAll((stamp) => now - stamp >= TimeSpan.FromMinutes(1));
                    if (_requestStamps.Count < limit) _requestStamps.Add(now);
                    else wait = TimeSpan.FromMinutes(1) - (now - _requestStamps[0]);
                }
                if (wait <= TimeSpan.Zero) return;
                await Delay(wait, cancellationToken).ConfigureAwait(false);
            }
        }

        private void HeartbeatTick(object state)
        {
            try
            {
                if (_terminal || _finishStarted || _closed || Now() - _lastSentAt < Heartbeat()) return;
                _ = UpdateAsync(null);
            }
            catch { }
        }

        private void OnProcessExit(object sender, EventArgs args)
        {
            FinishForShutdown();
        }

        private void FinishForShutdown()
        {
            try
            {
                Task<StatusHubResult<StatusHubSessionSnapshot>> finishTask;
                bool startFinish;
                lock (_stateLock)
                {
                    if (_cleanupDone) return;
                    _closing = true;
                    startFinish = !_terminal && _finishTask == null;
                    finishTask = _finishTask;
                }
                StopHeartbeat();
                if (startFinish) finishTask = FinishAsync("waiting", null, CancellationToken.None);
                if (finishTask != null)
                {
                    try { finishTask.Wait(FinishDeadline()); } catch { }
                    if (!finishTask.IsCompleted) return;
                }
                CloseCore();
            }
            catch { }
        }

        private void CloseCore()
        {
            bool disposeTransport = false;
            bool unregisterProcessExit = false;
            lock (_stateLock)
            {
                if (_cleanupDone) return;
                _cleanupDone = true;
                _closed = true;
                disposeTransport = _ownsTransport;
                unregisterProcessExit = _processExitRegistered;
                _processExitRegistered = false;
            }
            StopHeartbeat();
            if (unregisterProcessExit)
            {
                try { AppDomain.CurrentDomain.ProcessExit -= OnProcessExit; } catch { }
            }
            if (disposeTransport && _transport is IDisposable disposable) disposable.Dispose();
        }

        private void StopHeartbeat()
        {
            try { if (_heartbeatTimer != null) _heartbeatTimer.Dispose(); } catch { }
        }

        private StatusHubSessionSnapshot CurrentSnapshot()
        {
            lock (_stateLock)
            {
                return StatusHubWire.Snapshot(JsonValue.Object().Set("id", _sessionId).Set("status", _state.Status).Set("title", _state.Title ?? string.Empty).Set("repository", _state.Repository ?? string.Empty).Set("branch", _state.Branch ?? string.Empty));
            }
        }

        private void RecordDegraded(string code, string message, bool temporary)
        {
            LastError = message;
            if (string.IsNullOrEmpty(DegradedSince)) DegradedSince = Now().ToString("o", CultureInfo.InvariantCulture);
            _degradedUntil = temporary ? Now().Add(GetProbeRetry()) : DateTimeOffset.MaxValue;
        }

        private StatusHubResult<T> RecordDegradedResult<T>(string code, string message, bool temporary = false)
        {
            RecordDegraded(code, message, temporary);
            return StatusHubResult<T>.Failure(code, message, degraded: true, warnings: _warnings);
        }

        private bool IsTemporaryDegraded()
        {
            lock (_stateLock)
            {
                if (_degradedUntil == DateTimeOffset.MaxValue) return false;
                if (_degradedUntil != default(DateTimeOffset) && Now() < _degradedUntil) return true;
                if (_degradedUntil != default(DateTimeOffset))
                {
                    _degradedUntil = default(DateTimeOffset);
                    DegradedSince = string.Empty;
                    LastError = string.Empty;
                }
                return false;
            }
        }

        private void Recover()
        {
            _degradedUntil = default(DateTimeOffset);
            DegradedSince = string.Empty;
            LastError = string.Empty;
            LastSuccessAt = Now().ToString("o", CultureInfo.InvariantCulture);
        }

        private string IngestToken() { return _options.IngestToken ?? Environment.GetEnvironmentVariable("AGENT_INGEST_TOKEN") ?? string.Empty; }
        private DateTimeOffset Now() { try { return _options.Clock == null ? DateTimeOffset.UtcNow : _options.Clock(); } catch { return DateTimeOffset.UtcNow; } }
        private TimeSpan Timeout() { return _options.Timeout <= TimeSpan.Zero ? TimeSpan.FromSeconds(10) : _options.Timeout; }
        private TimeSpan CoalesceWindow() { return _options.CoalesceWindow < TimeSpan.Zero ? TimeSpan.Zero : _options.CoalesceWindow; }
        private TimeSpan Heartbeat() { return _options.HeartbeatInterval <= TimeSpan.Zero ? TimeSpan.Zero : (_options.HeartbeatInterval < TimeSpan.FromMinutes(2) ? TimeSpan.FromMinutes(2) : _options.HeartbeatInterval); }
        private TimeSpan GetProbeRetry() { return _options.ProbeRetryInterval <= TimeSpan.Zero ? TimeSpan.FromMinutes(1) : _options.ProbeRetryInterval; }
        private TimeSpan FinishDeadline()
        {
            if (_options.FinishDeadline <= TimeSpan.Zero) return TimeSpan.FromSeconds(3);
            return _options.FinishDeadline > TimeSpan.FromSeconds(3) ? TimeSpan.FromSeconds(3) : _options.FinishDeadline;
        }
        private TimeSpan BackoffCap() { return _options.BackoffCap <= TimeSpan.Zero ? TimeSpan.FromSeconds(60) : _options.BackoffCap; }
        private async Task Delay(TimeSpan wait, CancellationToken cancellationToken)
        {
            if (wait <= TimeSpan.Zero) return;
            if (_options.DelayAsync != null) await _options.DelayAsync(wait, cancellationToken).ConfigureAwait(false);
            else await Task.Delay(wait, cancellationToken).ConfigureAwait(false);
        }

        private TimeSpan Jitter(TimeSpan baseDelay)
        {
            double factor;
            lock (_rateLock) factor = 1.0 + ((Environment.TickCount & 1023) / 1023.0);
            return TimeSpan.FromMilliseconds(Math.Min(BackoffCap().TotalMilliseconds, baseDelay.TotalMilliseconds * factor));
        }

        private static string NormalizeBaseUrl(string value, bool explicitValue)
        {
            string candidate;
            return TryNormalizeBaseUrl(value, explicitValue, out candidate) ? candidate : string.Empty;
        }

        private static bool IsExactSessionKey(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length != StatusHubProtocol.SessionKeyLength) return false;
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (!((current >= '0' && current <= '9') || (current >= 'a' && current <= 'f'))) return false;
            }
            return true;
        }

        private static bool TryNormalizeBaseUrl(string value, bool explicitValue, out string normalized)
        {
            normalized = string.Empty;
            string candidate;
            if (explicitValue)
            {
                candidate = value;
            }
            else
            {
                string environmentValue = Environment.GetEnvironmentVariable("STATUS_HUB_URL");
                candidate = environmentValue == null ? StatusHubProtocol.DefaultBaseUrl : environmentValue;
            }
            candidate = candidate.Trim();
            if (string.IsNullOrEmpty(candidate)) return false;
            for (int index = 0; index < candidate.Length; index++)
            {
                char current = candidate[index];
                if (current < ' ' || current == '\u007f') return false;
            }
            Uri uri;
            if (!Uri.TryCreate(candidate, UriKind.Absolute, out uri)) return false;
            if ((uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || !string.IsNullOrEmpty(uri.UserInfo)) return false;
            if (!string.IsNullOrEmpty(uri.Fragment) || !string.IsNullOrEmpty(uri.Query)) return false;
            normalized = candidate.TrimEnd('/');
            return normalized.Length > 0;
        }

        private static TimeSpan? ParseRetryAfter(IReadOnlyDictionary<string, string> headers)
        {
            string value;
            if (headers == null || !headers.TryGetValue("retry-after", out value)) return null;
            double seconds;
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) && seconds >= 0) return TimeSpan.FromSeconds(Math.Min(60, seconds));
            DateTimeOffset date;
            if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out date))
            {
                TimeSpan wait = date - DateTimeOffset.UtcNow;
                return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
            }
            return null;
        }

        private static long? ParseHeaderLong(IReadOnlyDictionary<string, string> headers, string name)
        {
            string value;
            long parsed;
            return headers != null && headers.TryGetValue(name, out value) && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out parsed) && parsed >= 0 ? (long?)parsed : null;
        }

        private sealed class NullTransport : IStatusHubTransport
        {
            public Task<StatusHubTransportResponse> SendAsync(StatusHubTransportRequest request, CancellationToken cancellationToken)
            {
                return Task.FromResult<StatusHubTransportResponse>(null);
            }
        }
    }
}
