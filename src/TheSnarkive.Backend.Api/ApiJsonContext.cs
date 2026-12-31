using System.Text.Json;
using System.Text.Json.Serialization;

using TheSnarkive.Backend.Api.Features.RawEpisodes;

namespace TheSnarkive.Backend.Api;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RawEpisodeResponse))]
[JsonSerializable(typeof(RawEpisodePage))]
internal sealed partial class ApiJsonContext : JsonSerializerContext;