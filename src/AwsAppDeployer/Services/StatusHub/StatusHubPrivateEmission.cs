// Version-2 private-emission bridge for the Status Hub client.
//
// C# intentionally does not port the vocabulary guard. The guard owns a
// private dictionary that changes independently. This bridge asks the managed
// Node guard for the current digest and identity, builds only the structural
// metadata here, then pipes the exact UTF-8 JSON body to the canonical
// private-emission-preflight.mjs process. The byte string returned here is the
// same byte string the HTTP transport must send.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StatusHub
{
    public sealed class StatusHubPrivateEmissionResult
    {
        public bool Ok { get; private set; }
        public string Code { get; private set; }
        public string Error { get; private set; }
        public string Body { get; private set; }

        private StatusHubPrivateEmissionResult() { }

        internal static StatusHubPrivateEmissionResult Success(string body)
        {
            return new StatusHubPrivateEmissionResult { Ok = true, Code = string.Empty, Error = string.Empty, Body = body ?? string.Empty };
        }

        internal static StatusHubPrivateEmissionResult Failure(string code, string error)
        {
            return new StatusHubPrivateEmissionResult { Ok = false, Code = code ?? "PRIVATE_EMISSION_FAILED", Error = error ?? "Private emission could not be validated.", Body = string.Empty };
        }
    }

    public static class StatusHubPrivateEmission
    {
        public const int Version = 2;
        public const int MaxPreflightInputBytes = 128 * 1024;
        private const int ProcessTimeoutMs = 10000;
        private static readonly object CredentialLock = new object();
        private static NodeCredential CachedCredential;
        private static CredentialKey CachedCredentialKey;
        private static Task<NodeCredential> InFlightCredentialTask;
        private static CredentialKey InFlightCredentialKey;
        private static int InFlightCredentialEpoch;
        private static int CredentialEpoch;

        private sealed class CredentialKey
        {
            public string NodePath;
            public string GuardPath;
            public string PreflightPath;

            public bool Matches(CredentialKey other)
            {
                return other != null
                    && string.Equals(NodePath, other.NodePath, StringComparison.Ordinal)
                    && string.Equals(GuardPath, other.GuardPath, StringComparison.Ordinal)
                    && string.Equals(PreflightPath, other.PreflightPath, StringComparison.Ordinal);
            }
        }

        private sealed class NodeCredential
        {
            public string Password;
            public string Identity;
            public string NodePath;
            public string GuardPath;
            public string PreflightPath;
        }

        public static void ResetCredentialCache()
        {
            lock (CredentialLock)
            {
                CredentialEpoch++;
                CachedCredential = null;
                CachedCredentialKey = null;
            }
        }

        public static Task<StatusHubPrivateEmissionResult> BuildAndValidateAsync(
            JsonValue payload,
            bool includeAgentIdentity,
            CancellationToken cancellationToken,
            string preflightPath = null)
        {
            return BuildAndValidateCoreAsync(payload, includeAgentIdentity, cancellationToken, preflightPath);
        }

        public static Task<StatusHubPrivateEmissionResult> BuildAndValidateAsync(
            JsonValue payload,
            bool includeAgentIdentity = false,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            return BuildAndValidateCoreAsync(payload, includeAgentIdentity, cancellationToken, null);
        }

        private static async Task<StatusHubPrivateEmissionResult> BuildAndValidateCoreAsync(
            JsonValue payload,
            bool includeAgentIdentity,
            CancellationToken cancellationToken,
            string preflightPath)
        {
            if (payload == null || payload.Kind != JsonKind.Object)
                return StatusHubPrivateEmissionResult.Failure("INVALID_PAYLOAD", "Private emission needs a JSON object payload.");

            StatusHubPrivateEmissionResult first = await BuildOnceAsync(payload, includeAgentIdentity, cancellationToken, preflightPath).ConfigureAwait(false);
            if (first.Ok || first.Code != "STALE_VOCABULARY_PASSWORD") return first;

            // A dictionary update can race a long-running client. Refresh the
            // in-memory digest once, and only once, for this emission.
            ResetCredentialCache();
            StatusHubPrivateEmissionResult second = await BuildOnceAsync(payload, includeAgentIdentity, cancellationToken, preflightPath).ConfigureAwait(false);
            if (second.Code == "STALE_VOCABULARY_PASSWORD")
                return StatusHubPrivateEmissionResult.Failure("STALE_VOCABULARY_PASSWORD", "The private-emission vocabulary digest remained stale after one refresh.");
            return second;
        }

        private static async Task<StatusHubPrivateEmissionResult> BuildOnceAsync(
            JsonValue payload,
            bool includeAgentIdentity,
            CancellationToken cancellationToken,
            string preflightPath)
        {
            if (cancellationToken.IsCancellationRequested)
                return StatusHubPrivateEmissionResult.Failure("CANCELLED", "Private-emission validation was cancelled.");

            string resolvedPreflight = ResolvePreflightPath(preflightPath);
            if (string.IsNullOrEmpty(resolvedPreflight))
                return StatusHubPrivateEmissionResult.Failure("PREFLIGHT_UNAVAILABLE", "The canonical private-emission preflight could not be resolved.");

            NodeCredential credential = await GetCredentialAsync(resolvedPreflight, cancellationToken).ConfigureAwait(false);
            if (credential == null)
                return StatusHubPrivateEmissionResult.Failure("NODE_UNAVAILABLE", "Node and the canonical vocabulary guard are required for private-emission validation.");

            JsonValue enriched = payload.Clone();
            enriched.Remove("privateEmission");
            if (includeAgentIdentity)
            {
                enriched.Set("agent", credential.Identity);
            }
            else
            {
                enriched.Remove("agent");
            }

            JsonValue fields = JsonValue.Array();
            if (includeAgentIdentity)
            {
                JsonValue part = JsonValue.Object()
                    .Set("text", credential.Identity)
                    .Set("owner", "agent")
                    .Set("subject", "assistant-identity")
                    .Set("boundary", "agent-prose");
                JsonValue field = JsonValue.Object()
                    .Set("path", "/agent")
                    .Set("parts", JsonValue.Array().AddAndReturn(part));
                fields.Add(field);
            }

            JsonValue metadata = JsonValue.Object()
                .Set("version", Version)
                .Set("audience", "private")
                .Set("producer", "agent")
                .Set("vocabularyPassword", credential.Password)
                .Set("fields", fields)
                .Set("announcements", JsonValue.Object().Set("version", 1).Set("boundarySequence", 1).Set("events", JsonValue.Array()));
            enriched.Set("privateEmission", metadata);
            string body = StatusHubJson.Serialize(enriched);
            if (Encoding.UTF8.GetByteCount(body) > StatusHubPrivateEmission.MaxPreflightInputBytes)
                return StatusHubPrivateEmissionResult.Failure("PAYLOAD_TOO_LARGE", "Private-emission JSON exceeds the bounded preflight input size.");

            StatusHubChildResult result = await RunNodeAsync(resolvedPreflight, body, credential.NodePath, cancellationToken).ConfigureAwait(false);
            if (!result.Started) return StatusHubPrivateEmissionResult.Failure("NODE_UNAVAILABLE", "The Node private-emission preflight could not be started.");
            if (result.TimedOut) return StatusHubPrivateEmissionResult.Failure("PREFLIGHT_TIMEOUT", "The private-emission preflight exceeded its bounded deadline.");
            if (result.OutputTooLarge) return StatusHubPrivateEmissionResult.Failure("PREFLIGHT_OUTPUT_TOO_LARGE", "The private-emission preflight output exceeded its bounded size.");
            if (result.OutputReadFailed) return StatusHubPrivateEmissionResult.Failure("PREFLIGHT_OUTPUT_FAILED", "The private-emission preflight output could not be read.");
            string code = ReadCode(result.StandardError);
            if (result.ExitCode != 0)
            {
                if (string.IsNullOrEmpty(code)) code = "PRIVATE_EMISSION_REJECTED";
                return StatusHubPrivateEmissionResult.Failure(code, "The canonical private-emission preflight rejected this payload.");
            }
            if (!PreflightSaysOk(result.StandardOutput))
                return StatusHubPrivateEmissionResult.Failure("PREFLIGHT_INVALID_RESULT", "The canonical private-emission preflight returned an invalid result.");
            return StatusHubPrivateEmissionResult.Success(body);
        }

        private static string ResolvePreflightPath(string explicitPath)
        {
            string configured = !string.IsNullOrWhiteSpace(explicitPath)
                ? explicitPath
                : Environment.GetEnvironmentVariable("STATUS_HUB_PRIVATE_EMISSION_PREFLIGHT");
            if (string.IsNullOrWhiteSpace(configured)) return string.Empty;
            try { return File.Exists(configured) ? Path.GetFullPath(configured) : string.Empty; }
            catch { return string.Empty; }
        }

        private static string ResolveGuardPath(string preflightPath)
        {
            string configured = Environment.GetEnvironmentVariable("STATUS_HUB_PRIVATE_EMISSION_GUARD");
            if (!string.IsNullOrEmpty(configured))
            {
                try { if (File.Exists(configured)) return Path.GetFullPath(configured); } catch { }
            }
            try
            {
                string sibling = Path.Combine(Path.GetDirectoryName(preflightPath), "private-emission-guard.mjs");
                if (File.Exists(sibling)) return Path.GetFullPath(sibling);
            }
            catch { }
            return string.Empty;
        }

        private static async Task<NodeCredential> GetCredentialAsync(string preflightPath, CancellationToken cancellationToken)
        {
            string guardPath = ResolveGuardPath(preflightPath);
            string node = ResolveNode();
            if (string.IsNullOrEmpty(guardPath) || string.IsNullOrEmpty(node)) return null;
            CredentialKey key = new CredentialKey { NodePath = node, GuardPath = guardPath, PreflightPath = preflightPath };
            Task<NodeCredential> probe;
            int epoch;
            lock (CredentialLock)
            {
                epoch = CredentialEpoch;
                if (CachedCredential != null && CachedCredentialKey != null && CachedCredentialKey.Matches(key)) return CachedCredential;
                if (InFlightCredentialTask != null && InFlightCredentialKey != null && InFlightCredentialEpoch == epoch && InFlightCredentialKey.Matches(key))
                {
                    probe = InFlightCredentialTask;
                }
                else
                {
                    probe = ProbeCredentialAsync(preflightPath, guardPath, node, cancellationToken);
                    InFlightCredentialTask = probe;
                    InFlightCredentialKey = key;
                    InFlightCredentialEpoch = epoch;
                }
            }
            NodeCredential result = null;
            try { result = await probe.ConfigureAwait(false); } catch { }
            lock (CredentialLock)
            {
                if (ReferenceEquals(InFlightCredentialTask, probe))
                {
                    InFlightCredentialTask = null;
                    InFlightCredentialKey = null;
                    if (result != null && epoch == CredentialEpoch)
                    {
                        CachedCredential = result;
                        CachedCredentialKey = key;
                    }
                }
            }
            return result;
        }

        private static async Task<NodeCredential> ProbeCredentialAsync(string preflightPath, string guardPath, string node, CancellationToken cancellationToken)
        {
            const string script = "import { pathToFileURL } from 'node:url'; const m = await import(pathToFileURL(process.argv[1]).href); process.stdout.write(JSON.stringify({password:m.vocabularyPassword(),identity:m.PRIVATE_ASSISTANT_IDENTITY}));";
            StatusHubChildResult result = await StatusHubProcess.RunAsync(node, "--input-type=module -e " + Quote(script) + " " + Quote(guardPath), string.Empty, string.Empty, ProcessTimeoutMs, 32 * 1024, 16 * 1024, cancellationToken).ConfigureAwait(false);
            if (!result.Started || result.TimedOut || result.OutputTooLarge || result.OutputReadFailed || result.ExitCode != 0) return null;
            JsonValue parsed;
            string error;
            if (!StatusHubJson.TryParse(result.StandardOutput, out parsed, out error) || parsed.Kind != JsonKind.Object) return null;
            string password = ReadString(parsed, "password");
            string identity = ReadString(parsed, "identity");
            if (password.Length != 64 || !IsLowerHex(password) || string.IsNullOrEmpty(identity)) return null;
            return new NodeCredential { Password = password, Identity = identity, NodePath = node, GuardPath = guardPath, PreflightPath = preflightPath };
        }

        private static string ResolveNode()
        {
            string configured = Environment.GetEnvironmentVariable("STATUS_HUB_NODE");
            if (!string.IsNullOrEmpty(configured)) return configured;
            return "node";
        }

        private static async Task<StatusHubChildResult> RunNodeAsync(string preflightPath, string body, string node, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(node)) return new StatusHubChildResult { ExitCode = -1 };
            return await StatusHubProcess.RunAsync(node, Quote(preflightPath), string.Empty, body, ProcessTimeoutMs, 32 * 1024, 16 * 1024, cancellationToken).ConfigureAwait(false);
        }

        private static bool PreflightSaysOk(string output)
        {
            JsonValue parsed;
            string error;
            return StatusHubJson.TryParse(output, out parsed, out error)
                && parsed.Kind == JsonKind.Object
                && parsed.Get("ok") != null
                && parsed.Get("ok").AsBool(false);
        }

        private static string ReadCode(string errorOutput)
        {
            JsonValue parsed;
            string error;
            if (StatusHubJson.TryParse(errorOutput, out parsed, out error) && parsed.Kind == JsonKind.Object)
            {
                JsonValue codeValue = parsed.Get("code");
                string code = codeValue == null ? string.Empty : codeValue.AsString(string.Empty);
                if (!string.IsNullOrEmpty(code)) return code;
            }
            return string.Empty;
        }

        private static string Quote(string value)
        {
            string input = value ?? string.Empty;
            StringBuilder output = new StringBuilder(input.Length + 2);
            output.Append('"');
            int slashes = 0;
            for (int index = 0; index < input.Length; index++)
            {
                char current = input[index];
                if (current == '\\') { slashes++; continue; }
                if (current == '"')
                {
                    output.Append('\\', slashes * 2 + 1).Append('"');
                    slashes = 0;
                    continue;
                }
                output.Append('\\', slashes).Append(current);
                slashes = 0;
            }
            output.Append('\\', slashes * 2).Append('"');
            return output.ToString();
        }

        private static bool IsLowerHex(string value)
        {
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (!((current >= '0' && current <= '9') || (current >= 'a' && current <= 'f'))) return false;
            }
            return true;
        }

        private static string ReadString(JsonValue value, string name)
        {
            if (value == null || value.Kind != JsonKind.Object) return string.Empty;
            JsonValue child = value.Get(name);
            return child == null ? string.Empty : child.AsString(string.Empty);
        }
    }

    internal static class StatusHubJsonValueExtensions
    {
        public static JsonValue AddAndReturn(this JsonValue value, JsonValue child)
        {
            value.Add(child);
            return value;
        }

        public static void Remove(this JsonValue value, string name)
        {
            if (value == null || value.Kind != JsonKind.Object || value.Members == null) return;
            for (int index = value.Members.Count - 1; index >= 0; index--)
            {
                if (value.Members[index].Key == name) value.Members.RemoveAt(index);
            }
        }
    }
}
